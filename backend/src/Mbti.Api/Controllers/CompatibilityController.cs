using System.Text.Json;
using Mbti.Api.Contracts;
using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Domain.Interfaces;
using Mbti.Domain.Models;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

[ApiController]
[Route("api/compatibility")]
public class CompatibilityController(
    MbtiDbContext db,
    IReportGenerator reportGenerator,
    IConfiguration configuration) : ControllerBase
{
    private int CompatPriceCents => configuration.GetValue("Pricing:CoupleCompatibilityReportCents", 990);

    [HttpGet("initiator/{shareCode}")]
    public async Task<ActionResult<object>> GetInitiatorInfo(string shareCode, CancellationToken cancellationToken)
    {
        var code = shareCode.Trim().ToUpperInvariant();
        var session = await db.TestSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ShareCode == code, cancellationToken);

        if (session is null)
        {
            return NotFound(new { message = "发起人的测评短码不存在" });
        }

        var profile = MbtiCatalog.GetProfile(session.ResultType);
        var pairedCount = await db.CompatibilityRecords
            .AsNoTracking()
            .CountAsync(c => c.InitiatorSessionId == session.Id && c.PartnerSessionId != null, cancellationToken);

        return Ok(new
        {
            shareCode = session.ShareCode,
            nickname = string.IsNullOrWhiteSpace(session.Nickname) ? "神秘好友" : session.Nickname!,
            fullTypeCode = $"{profile.TypeCode}-{session.IdentityVariant}",
            title = profile.Title,
            group = profile.Group,
            motto = profile.Motto,
            pairedCount
        });
    }

    [HttpPost("invite")]
    public async Task<ActionResult<object>> CreateInvite(
        [FromBody] CreateCompatibilityInviteRequest request,
        CancellationToken cancellationToken)
    {
        var code = request.InitiatorShareCode.Trim().ToUpperInvariant();
        var session = await db.TestSessions.FirstOrDefaultAsync(s => s.ShareCode == code, cancellationToken);
        if (session is null)
        {
            return NotFound(new { message = "发起人的测评短码不存在" });
        }

        // 若该发起人已有未完成合盘邀请，直接复用
        var existingOpen = await db.CompatibilityRecords
            .FirstOrDefaultAsync(c => c.InitiatorSessionId == session.Id && c.PartnerSessionId == null, cancellationToken);

        if (existingOpen is not null)
        {
            return Ok(new { inviteCode = existingOpen.InviteCode });
        }

        var record = new CompatibilityRecord
        {
            InviteCode = ApiHelpers.GenerateCode(8),
            InitiatorSessionId = session.Id,
            RelationArchetype = "等待好友入座",
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.CompatibilityRecords.Add(record);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new { inviteCode = record.InviteCode });
    }

    [HttpPost("pair")]
    public async Task<ActionResult<CompatibilityPreview>> PairByShareCode(
        [FromBody] PairCompatibilityRequest request,
        CancellationToken cancellationToken)
    {
        var partnerCode = request.PartnerShareCode.Trim().ToUpperInvariant();
        var partnerSession = await db.TestSessions.FirstOrDefaultAsync(s => s.ShareCode == partnerCode, cancellationToken);
        if (partnerSession is null)
        {
            return NotFound(new { message = "未找到好友的测评短码，请核对后重试" });
        }

        CompatibilityRecord? record = null;
        TestSession? initiatorSession = null;

        if (!string.IsNullOrWhiteSpace(request.InviteCode))
        {
            var inv = request.InviteCode.Trim().ToUpperInvariant();
            record = await db.CompatibilityRecords
                .Include(c => c.InitiatorSession)
                .FirstOrDefaultAsync(c => c.InviteCode == inv, cancellationToken);

            if (record is null)
            {
                return NotFound(new { message = "合盘邀请码不存在" });
            }

            if (record.PartnerSessionId is not null)
            {
                return BadRequest(new { message = "该合盘邀请已完成配对，请重新发起新的邀请" });
            }

            initiatorSession = record.InitiatorSession;
        }
        else if (!string.IsNullOrWhiteSpace(request.InitiatorShareCode))
        {
            var initCode = request.InitiatorShareCode.Trim().ToUpperInvariant();
            initiatorSession = await db.TestSessions.FirstOrDefaultAsync(s => s.ShareCode == initCode, cancellationToken);
            if (initiatorSession is null)
            {
                return NotFound(new { message = "发起人测评短码不存在" });
            }
        }
        else
        {
            return BadRequest(new { message = "请提供合盘邀请码或发起人短码" });
        }

        if (initiatorSession is null)
        {
            return NotFound(new { message = "发起人测评记录不存在" });
        }

        if (initiatorSession.Id == partnerSession.Id)
        {
            return BadRequest(new { message = "不能与同一份测评记录进行双人合盘，请填写好友的短码" });
        }

        var initScores = JsonSerializer.Deserialize<AssessmentScores>(initiatorSession.ScoresJson) ?? new AssessmentScores();
        var partScores = JsonSerializer.Deserialize<AssessmentScores>(partnerSession.ScoresJson) ?? new AssessmentScores();
        var analysis = CompatibilityEngine.Analyze(initiatorSession, partnerSession, initScores, partScores);

        if (record is null)
        {
            var existingPair = await db.CompatibilityRecords
                .FirstOrDefaultAsync(
                    c => c.InitiatorSessionId == initiatorSession.Id && c.PartnerSessionId == partnerSession.Id,
                    cancellationToken);

            if (existingPair is not null)
            {
                return await GetByInviteCode(existingPair.InviteCode, cancellationToken);
            }

            record = new CompatibilityRecord
            {
                InviteCode = ApiHelpers.GenerateCode(8),
                InitiatorSessionId = initiatorSession.Id,
                CreatedAt = DateTimeOffset.UtcNow
            };
            db.CompatibilityRecords.Add(record);
        }

        record.PartnerSessionId = partnerSession.Id;
        record.OverallScore = analysis.Score;
        record.RelationArchetype = analysis.Archetype;
        record.SummaryJson = JsonSerializer.Serialize(new { analysis.FreeSummary, analysis.SparkPoints });
        record.CompletedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        var preview = reportGenerator.BuildCompatibilityPreview(
            record, initiatorSession, partnerSession, initScores, partScores, CompatPriceCents);

        return Ok(preview);
    }

    [HttpGet("{inviteCode}")]
    public async Task<ActionResult<CompatibilityPreview>> GetByInviteCode(string inviteCode, CancellationToken cancellationToken)
    {
        var inv = inviteCode.Trim().ToUpperInvariant();
        var record = await db.CompatibilityRecords
            .AsNoTracking()
            .Include(c => c.InitiatorSession)
            .Include(c => c.PartnerSession)
            .FirstOrDefaultAsync(c => c.InviteCode == inv, cancellationToken);

        if (record is null || record.InitiatorSession is null)
        {
            return NotFound(new { message = "未找到该双人合盘记录" });
        }

        var initScores = JsonSerializer.Deserialize<AssessmentScores>(record.InitiatorSession.ScoresJson) ?? new AssessmentScores();
        AssessmentScores? partScores = record.PartnerSession is not null
            ? JsonSerializer.Deserialize<AssessmentScores>(record.PartnerSession.ScoresJson)
            : null;

        var preview = reportGenerator.BuildCompatibilityPreview(
            record, record.InitiatorSession, record.PartnerSession, initScores, partScores, CompatPriceCents);

        if (record.PartnerSession is not null && partScores is not null)
        {
            var isPaid = await db.Orders.AsNoTracking().AnyAsync(
                o => o.ProductType == ProductType.CoupleCompatibilityReport &&
                     o.TargetId == record.InviteCode &&
                     o.Status == OrderStatus.Paid,
                cancellationToken);

            if (isPaid)
            {
                preview.IsUnlocked = true;
                preview.FullReport = reportGenerator.BuildCompatibilityFull(
                    record, record.InitiatorSession, record.PartnerSession, initScores, partScores);
            }
        }

        return Ok(preview);
    }
}
