using System.Security.Cryptography;
using System.Text;
using Mbti.Domain.Entities;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

public record PasskeyAuthRequest(string AccountKey, string Pin);

[ApiController]
[Route("api/passkey")]
public class PasskeyController(MbtiDbContext db) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<object>> GetMyPasskey(CancellationToken cancellationToken)
    {
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var passkey = await db.UserPasskeys.AsNoTracking()
            .FirstOrDefaultAsync(p => p.PrimaryVisitorToken == visitorToken, cancellationToken);

        return Ok(new
        {
            isBound = passkey is not null,
            accountKey = passkey?.AccountKey,
            lastLoginAt = passkey?.LastLoginAt
        });
    }

    [HttpPost("bind")]
    public async Task<ActionResult<object>> BindPasskey(
        [FromBody] PasskeyAuthRequest request,
        CancellationToken cancellationToken)
    {
        var accountKey = NormalizeAccountKey(request.AccountKey);
        var pin = (request.Pin ?? string.Empty).Trim();

        if (accountKey.Length < 3 || accountKey.Length > 32)
        {
            return BadRequest(new { message = "通行令账号需为 3–32 位（手机号或自定义英文/数字）" });
        }
        if (pin.Length != 6 || !pin.All(char.IsDigit))
        {
            return BadRequest(new { message = "安全口令须为 6 位纯数字" });
        }

        var currentToken = ApiHelpers.ResolveVisitorToken(Request);
        var existing = await db.UserPasskeys.FirstOrDefaultAsync(p => p.AccountKey == accountKey, cancellationToken);

        if (existing is not null)
        {
            if (!VerifyPin(pin, existing.Salt, existing.PinHash))
            {
                return Conflict(new { message = "该账号已被注册且口令不匹配，若为你本人账号请直接点击「同步登录」" });
            }

            var merged = await MergeVisitorAssetsAsync(currentToken, existing.PrimaryVisitorToken, cancellationToken);
            existing.LastLoginAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            return Ok(new
            {
                primaryVisitorToken = existing.PrimaryVisitorToken,
                accountKey = existing.AccountKey,
                mergedCount = merged,
                message = "已验证通行令并同步合并当前浏览器资产"
            });
        }

        var salt = Guid.NewGuid().ToString("N")[..16];
        var passkey = new UserPasskey
        {
            AccountKey = accountKey,
            Salt = salt,
            PinHash = HashPin(pin, salt),
            PrimaryVisitorToken = currentToken,
            CreatedAt = DateTimeOffset.UtcNow,
            LastLoginAt = DateTimeOffset.UtcNow
        };

        db.UserPasskeys.Add(passkey);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            primaryVisitorToken = passkey.PrimaryVisitorToken,
            accountKey = passkey.AccountKey,
            mergedCount = 0,
            message = "心镜通行令绑定成功，日后换设备输入账号与 6 位口令即可找回全部星图与权益"
        });
    }

    [HttpPost("login")]
    public async Task<ActionResult<object>> LoginPasskey(
        [FromBody] PasskeyAuthRequest request,
        CancellationToken cancellationToken)
    {
        var accountKey = NormalizeAccountKey(request.AccountKey);
        var pin = (request.Pin ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(accountKey) || pin.Length != 6)
        {
            return BadRequest(new { message = "请输入完整的通行令账号与 6 位数字口令" });
        }

        var passkey = await db.UserPasskeys.FirstOrDefaultAsync(p => p.AccountKey == accountKey, cancellationToken);
        if (passkey is null || !VerifyPin(pin, passkey.Salt, passkey.PinHash))
        {
            return Unauthorized(new { message = "通行令账号或 6 位口令有误" });
        }

        var currentToken = ApiHelpers.ResolveVisitorToken(Request);
        var merged = await MergeVisitorAssetsAsync(currentToken, passkey.PrimaryVisitorToken, cancellationToken);
        passkey.LastLoginAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            primaryVisitorToken = passkey.PrimaryVisitorToken,
            accountKey = passkey.AccountKey,
            mergedCount = merged,
            message = merged > 0
                ? $"已成功同步通行令，并合并当前设备 {merged} 条记录"
                : "已成功同步你的心镜通行令资产"
        });
    }

    private async Task<int> MergeVisitorAssetsAsync(
        string fromToken,
        string toToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fromToken) ||
            string.Equals(fromToken, toToken, StringComparison.Ordinal))
        {
            return 0;
        }

        int count = 0;

        var testSessions = await db.TestSessions.Where(x => x.VisitorToken == fromToken).ToListAsync(cancellationToken);
        foreach (var item in testSessions) { item.VisitorToken = toToken; count++; }

        var attachmentSessions = await db.AttachmentSessions.Where(x => x.VisitorToken == fromToken).ToListAsync(cancellationToken);
        foreach (var item in attachmentSessions) { item.VisitorToken = toToken; count++; }

        var orders = await db.Orders.Where(x => x.VisitorToken == fromToken).ToListAsync(cancellationToken);
        foreach (var item in orders) { item.VisitorToken = toToken; count++; }

        var followUps = await db.AiFollowUps.Where(x => x.VisitorToken == fromToken).ToListAsync(cancellationToken);
        foreach (var item in followUps) { item.VisitorToken = toToken; count++; }

        var strategistSessions = await db.StrategistSessions.Where(x => x.VisitorToken == fromToken).ToListAsync(cancellationToken);
        foreach (var item in strategistSessions) { item.VisitorToken = toToken; count++; }

        return count;
    }

    private static string NormalizeAccountKey(string? raw)
        => (raw ?? string.Empty).Trim().ToLowerInvariant();

    private static string HashPin(string pin, string salt)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}:{pin}"));
        return Convert.ToHexString(bytes);
    }

    private static bool VerifyPin(string pin, string salt, string expectedHash)
        => string.Equals(HashPin(pin, salt), expectedHash, StringComparison.Ordinal);
}
