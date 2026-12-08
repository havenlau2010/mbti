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

public record UpdateRelationTagRequest(string? RelationTag);

[ApiController]
[Route("api/compatibility")]
public class CompatibilityController(
    MbtiDbContext db,
    IReportGenerator reportGenerator,
    IAiInsightService aiInsightService,
    IConfiguration configuration) : ControllerBase
{
    private const int MaxCoupleAiFollowUps = 3;
    private int CompatPriceCents => configuration.GetValue("Pricing:CoupleCompatibilityReportCents", 690);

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

    [HttpGet("{inviteCode}/ai-followups")]
    public async Task<ActionResult<AiFollowUpStatusResponse>> GetCoupleAiFollowUps(
        string inviteCode,
        CancellationToken cancellationToken)
    {
        var inv = inviteCode.Trim().ToUpperInvariant();
        var record = await db.CompatibilityRecords
            .AsNoTracking()
            .Include(c => c.InitiatorSession)
            .Include(c => c.PartnerSession)
            .FirstOrDefaultAsync(c => c.InviteCode == inv, cancellationToken);

        if (record is null || record.InitiatorSession is null || record.PartnerSession is null)
        {
            return NotFound(new { message = "双人合盘记录不存在或尚未完成配对" });
        }

        var isPaid = await db.Orders.AsNoTracking().AnyAsync(
            o => o.ProductType == ProductType.CoupleCompatibilityReport &&
                 o.TargetId == inv &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        if (!isPaid)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "请先启封双人合盘说明书后再使用双人关系 AI 参谋" });
        }

        var markerKey = $"COMPAT:{inv}";
        var history = await db.AiFollowUps
            .AsNoTracking()
            .Where(x => x.ShareCode == markerKey)
            .OrderBy(x => x.CreatedAt)
            .Select(x => new AiFollowUpItemDto(x.Id, x.Question, x.Answer, x.IsFallback, x.CreatedAt))
            .ToListAsync(cancellationToken);

        var nameA = string.IsNullOrWhiteSpace(record.InitiatorSession.Nickname) ? record.InitiatorSession.ResultType : record.InitiatorSession.Nickname!;
        var nameB = string.IsNullOrWhiteSpace(record.PartnerSession.Nickname) ? record.PartnerSession.ResultType : record.PartnerSession.Nickname!;
        var intro = $"心镜双人关系参谋已就绪：基于 {nameA}（{record.InitiatorSession.ResultType}-{record.InitiatorSession.IdentityVariant}）与 {nameB}（{record.PartnerSession.ResultType}-{record.PartnerSession.IdentityVariant}）的「{record.RelationArchetype}」合盘参数，你们可共同提问最多 {MaxCoupleAiFollowUps} 个真实相处问题，即时获取破冰话术与沟通翻译。";

        return Ok(new AiFollowUpStatusResponse(
            intro,
            false,
            MaxCoupleAiFollowUps,
            Math.Max(0, MaxCoupleAiFollowUps - history.Count),
            history));
    }

    [HttpPost("{inviteCode}/ai-followups")]
    public async Task<ActionResult<object>> AskCoupleAiFollowUp(
        string inviteCode,
        [FromBody] AskAiFollowUpRequest request,
        CancellationToken cancellationToken)
    {
        var inv = inviteCode.Trim().ToUpperInvariant();
        var question = request.Question?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(question))
        {
            return BadRequest(new { message = "请输入你们想咨询的关系问题" });
        }
        if (question.Length > 200)
        {
            return BadRequest(new { message = "问题字数请控制在 200 字以内" });
        }

        var record = await db.CompatibilityRecords
            .AsNoTracking()
            .Include(c => c.InitiatorSession)
            .Include(c => c.PartnerSession)
            .FirstOrDefaultAsync(c => c.InviteCode == inv, cancellationToken);

        if (record is null || record.InitiatorSession is null || record.PartnerSession is null)
        {
            return NotFound(new { message = "双人合盘记录不存在或尚未完成配对" });
        }

        var isPaid = await db.Orders.AsNoTracking().AnyAsync(
            o => o.ProductType == ProductType.CoupleCompatibilityReport &&
                 o.TargetId == inv &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        if (!isPaid)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "请先启封双人合盘说明书后再使用双人关系 AI 参谋" });
        }

        var markerKey = $"COMPAT:{inv}";
        var usedCount = await db.AiFollowUps.CountAsync(x => x.ShareCode == markerKey, cancellationToken);
        if (usedCount >= MaxCoupleAiFollowUps)
        {
            return BadRequest(new { message = $"本合盘附赠的 {MaxCoupleAiFollowUps} 次关系参谋追问已全部使用" });
        }

        var initScores = JsonSerializer.Deserialize<AssessmentScores>(record.InitiatorSession.ScoresJson) ?? new AssessmentScores();
        var partScores = JsonSerializer.Deserialize<AssessmentScores>(record.PartnerSession.ScoresJson) ?? new AssessmentScores();
        var reply = await aiInsightService.AnswerCoupleFollowUpAsync(
            record, record.InitiatorSession, record.PartnerSession, initScores, partScores, question, cancellationToken);

        var item = new AiFollowUp
        {
            ShareCode = markerKey,
            VisitorToken = ApiHelpers.ResolveVisitorToken(Request),
            Question = question,
            Answer = reply.Content,
            IsFallback = reply.IsFallback,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.AiFollowUps.Add(item);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            item = new AiFollowUpItemDto(item.Id, item.Question, item.Answer, item.IsFallback, item.CreatedAt),
            remainingQuestions = Math.Max(0, MaxCoupleAiFollowUps - (usedCount + 1))
        });
    }

    [HttpPatch("{inviteCode}/tag")]
    public async Task<ActionResult<object>> UpdateRelationTag(
        string inviteCode,
        [FromBody] UpdateRelationTagRequest request,
        CancellationToken cancellationToken)
    {
        var inv = inviteCode.Trim().ToUpperInvariant();
        var record = await db.CompatibilityRecords.FirstOrDefaultAsync(c => c.InviteCode == inv, cancellationToken);
        if (record is null)
        {
            return NotFound(new { message = "未找到该合盘记录" });
        }

        var raw = request.RelationTag?.Trim();
        record.RelationTag = string.IsNullOrWhiteSpace(raw) ? null : raw[..Math.Min(raw.Length, 16)];
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new { inviteCode = record.InviteCode, relationTag = record.RelationTag });
    }
}
