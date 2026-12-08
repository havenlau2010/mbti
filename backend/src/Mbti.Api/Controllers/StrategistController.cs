using System.Text.Json;
using Mbti.Api.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Interfaces;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

public record AnalyzeChatRequest(
    string Scenario,
    string? OpponentLabel,
    string? OpponentMbti);

[ApiController]
[Route("api/strategist")]
public class StrategistController(
    MbtiDbContext db,
    IAiInsightService aiInsightService,
    EntitlementService entitlements,
    IConfiguration configuration) : ControllerBase
{
    private int PackPriceCents => configuration.GetValue("Pricing:AiStrategistPack20Cents", 690);
    private int PassPriceCents => configuration.GetValue("Pricing:AllAccessPass30DaysCents", 2490);

    [HttpGet("state")]
    public async Task<ActionResult<object>> GetState(CancellationToken cancellationToken)
    {
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var (total, used, remaining) = await entitlements.GetStrategistQuotaAsync(visitorToken, cancellationToken);
        var passExpiry = await entitlements.GetActivePassExpiryAsync(visitorToken, cancellationToken);

        var latestMbti = await db.TestSessions.AsNoTracking()
            .Where(s => s.VisitorToken == visitorToken)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var latestAttachment = await db.AttachmentSessions.AsNoTracking()
            .Where(a => a.VisitorToken == visitorToken)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var myProfileSummary = BuildMyProfileSummary(latestMbti, latestAttachment);

        // 提取星图好友用于一键带入对象画像
        var mySessionIds = await db.TestSessions.AsNoTracking()
            .Where(s => s.VisitorToken == visitorToken)
            .Select(s => s.Id)
            .ToListAsync(cancellationToken);

        var friends = new List<object>();
        if (mySessionIds.Count > 0)
        {
            var myIdSet = mySessionIds.ToHashSet();
            var compatList = (await db.CompatibilityRecords.AsNoTracking()
                .Include(c => c.InitiatorSession)
                .Include(c => c.PartnerSession)
                .Where(c => c.PartnerSessionId != null &&
                            (myIdSet.Contains(c.InitiatorSessionId) || myIdSet.Contains(c.PartnerSessionId.Value)))
                .ToListAsync(cancellationToken))
                .OrderByDescending(c => c.CompletedAt ?? c.CreatedAt)
                .Take(20)
                .ToList();

            foreach (var c in compatList)
            {
                var other = myIdSet.Contains(c.InitiatorSessionId) ? c.PartnerSession : c.InitiatorSession;
                if (other is null) continue;
                var label = string.IsNullOrWhiteSpace(other.Nickname) ? other.ResultType : other.Nickname!;
                friends.Add(new
                {
                    inviteCode = c.InviteCode,
                    label,
                    mbti = $"{other.ResultType}-{other.IdentityVariant}",
                    relationTag = c.RelationTag ?? "星图好友"
                });
            }
        }

        var historyRaw = await db.StrategistSessions.AsNoTracking()
            .Where(s => s.VisitorToken == visitorToken)
            .OrderByDescending(s => s.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        var history = historyRaw.Select(h =>
        {
            StrategistAnalysisResult? parsed = null;
            try { parsed = JsonSerializer.Deserialize<StrategistAnalysisResult>(h.AnalysisJson); } catch { }
            return new
            {
                id = h.Id,
                opponentLabel = h.OpponentLabel,
                opponentMbti = h.OpponentMbti,
                scenario = h.Scenario,
                analysis = parsed,
                createdAt = h.CreatedAt
            };
        }).ToList();

        return Ok(new
        {
            myProfileSummary,
            hasActivePass = passExpiry is not null,
            passExpiresAt = passExpiry,
            quotaTotal = total,
            quotaUsed = used,
            quotaRemaining = remaining,
            packPriceCents = PackPriceCents,
            passPriceCents = PassPriceCents,
            friends,
            history
        });
    }

    [HttpPost("analyze")]
    public async Task<ActionResult<object>> Analyze(
        [FromBody] AnalyzeChatRequest request,
        CancellationToken cancellationToken)
    {
        var scenario = request.Scenario?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(scenario))
        {
            return BadRequest(new { message = "请粘贴对方发来的话或简述沟通场景" });
        }
        if (scenario.Length > 500)
        {
            return BadRequest(new { message = "场景描述请控制在 500 字以内" });
        }

        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var (_, _, remaining) = await entitlements.GetStrategistQuotaAsync(visitorToken, cancellationToken);
        if (remaining <= 0)
        {
            return BadRequest(new
            {
                code = "QUOTA_EXCEEDED",
                message = "心镜军师免费及已购次数已用完，可购买 20 次锦囊包（¥6.9）或 30 天全享通票（¥24.9）"
            });
        }

        var latestMbti = await db.TestSessions.AsNoTracking()
            .Where(s => s.VisitorToken == visitorToken)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var latestAttachment = await db.AttachmentSessions.AsNoTracking()
            .Where(a => a.VisitorToken == visitorToken)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var mySummary = BuildMyProfileSummary(latestMbti, latestAttachment);
        var oppLabel = string.IsNullOrWhiteSpace(request.OpponentLabel) ? "沟通对象" : request.OpponentLabel.Trim()[..Math.Min(request.OpponentLabel.Trim().Length, 24)];
        var oppMbti = string.IsNullOrWhiteSpace(request.OpponentMbti) ? null : request.OpponentMbti.Trim().ToUpperInvariant()[..Math.Min(request.OpponentMbti.Trim().Length, 10)];
        var opponentSummary = oppMbti is not null ? $"{oppLabel}（{oppMbti}）" : oppLabel;

        var result = await aiInsightService.AnalyzeChatScenarioAsync(mySummary, opponentSummary, scenario, cancellationToken);

        var entity = new StrategistSession
        {
            VisitorToken = visitorToken,
            MyProfileSummary = mySummary,
            OpponentLabel = oppLabel,
            OpponentMbti = oppMbti,
            Scenario = scenario,
            AnalysisJson = JsonSerializer.Serialize(result),
            IsFallback = result.IsFallback,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.StrategistSessions.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            item = new
            {
                id = entity.Id,
                opponentLabel = entity.OpponentLabel,
                opponentMbti = entity.OpponentMbti,
                scenario = entity.Scenario,
                analysis = result,
                createdAt = entity.CreatedAt
            },
            quotaRemaining = Math.Max(0, remaining - 1)
        });
    }

    private static string BuildMyProfileSummary(TestSession? mbti, AttachmentSession? attachment)
    {
        var parts = new List<string>();
        if (mbti is not null)
        {
            parts.Add($"MBTI {mbti.ResultType}-{mbti.IdentityVariant}");
        }
        if (attachment is not null)
        {
            var styleName = attachment.AttachmentStyle switch
            {
                "Secure" => "安全依恋型",
                "Anxious" => "焦虑痴迷型",
                "Avoidant" => "疏离回避型",
                _ => "恐惧回避型"
            };
            parts.Add($"{styleName} · 主爱语{attachment.PrimaryLoveLanguage}");
        }
        return parts.Count > 0 ? string.Join(" / ", parts) : "未完成个人画像测试的探索者";
    }
}
