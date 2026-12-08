using System.Security.Cryptography;
using System.Text.Json;
using Mbti.Api.Contracts;
using Mbti.Api.Services;
using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Domain.Interfaces;
using Mbti.Domain.Models;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

internal static class ApiHelpers
{
    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";

    public static string GenerateCode(int length = 8)
    {
        Span<char> chars = stackalloc char[length];
        for (int i = 0; i < length; i++)
        {
            chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }
        return new string(chars);
    }

    public static string GeneratePin() => RandomNumberGenerator.GetInt32(100000, 999999).ToString();

    public static string ResolveVisitorToken(HttpRequest request)
    {
        if (request.Headers.TryGetValue("X-Visitor-Token", out var val) && !string.IsNullOrWhiteSpace(val))
        {
            return val.ToString().Trim();
        }
        return "anon_" + Guid.NewGuid().ToString("N")[..12];
    }

    public static string NormalizeChannel(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "direct";
        var cleaned = new string(raw.Trim().Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').Take(36).ToArray());
        return string.IsNullOrEmpty(cleaned) ? "direct" : cleaned.ToLowerInvariant();
    }
}

[ApiController]
[Route("api/assessments")]
public class AssessmentsController(
    MbtiDbContext db,
    PsychometricScoringService scoringService,
    IReportGenerator reportGenerator,
    IAiInsightService aiInsightService,
    EntitlementService entitlements,
    IConfiguration configuration) : ControllerBase
{
    private const string PersonalLetterMarker = "__PERSONAL_LETTER__";
    private const int MaxAiFollowUps = 3;
    private int PersonalPriceCents => configuration.GetValue("Pricing:PersonalDeepReportCents", 1290);
    private int BundlePriceCents => configuration.GetValue("Pricing:PersonalPlusCoupleBundleCents", 1690);

    [HttpPost]
    public async Task<ActionResult<object>> Submit(
        [FromBody] SubmitAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        var questionnaire = await db.Questionnaires
            .AsNoTracking()
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Code == request.QuestionnaireCode, cancellationToken);

        if (questionnaire is null)
        {
            return BadRequest(new { message = "无效的题库编码" });
        }

        if (request.Answers is null || request.Answers.Count == 0)
        {
            return BadRequest(new { message = "请至少提交作答数据" });
        }

        var (resultType, variant, scores) = scoringService.Score(questionnaire, request.Answers);
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var channel = ApiHelpers.NormalizeChannel(request.Channel);

        var session = new TestSession
        {
            ShareCode = ApiHelpers.GenerateCode(8),
            VisitorToken = visitorToken,
            Nickname = string.IsNullOrWhiteSpace(request.Nickname) ? null : request.Nickname.Trim()[..Math.Min(request.Nickname.Trim().Length, 24)],
            QuestionnaireCode = questionnaire.Code,
            AnswersJson = JsonSerializer.Serialize(request.Answers),
            ResultType = resultType,
            IdentityVariant = variant,
            ScoresJson = JsonSerializer.Serialize(scores),
            Channel = channel,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.TestSessions.Add(session);
        db.FunnelEvents.Add(new FunnelEvent
        {
            VisitorToken = visitorToken,
            EventName = "QuizComplete",
            Channel = channel,
            TargetId = session.ShareCode,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        string? completedInviteCode = null;
        if (!string.IsNullOrWhiteSpace(request.PairInitiatorShareCode))
        {
            var initiatorCode = request.PairInitiatorShareCode.Trim().ToUpperInvariant();
            var initiator = await db.TestSessions.FirstOrDefaultAsync(s => s.ShareCode == initiatorCode, cancellationToken);
            if (initiator is not null && initiator.Id != session.Id)
            {
                var initScores = JsonSerializer.Deserialize<AssessmentScores>(initiator.ScoresJson) ?? new AssessmentScores();
                var analysis = CompatibilityEngine.Analyze(initiator, session, initScores, scores);

                var compatRecord = new CompatibilityRecord
                {
                    InviteCode = ApiHelpers.GenerateCode(8),
                    InitiatorSessionId = initiator.Id,
                    PartnerSessionId = session.Id,
                    OverallScore = analysis.Score,
                    RelationArchetype = analysis.Archetype,
                    SummaryJson = JsonSerializer.Serialize(new { analysis.FreeSummary, analysis.SparkPoints }),
                    CreatedAt = DateTimeOffset.UtcNow,
                    CompletedAt = DateTimeOffset.UtcNow
                };

                db.CompatibilityRecords.Add(compatRecord);
                await db.SaveChangesAsync(cancellationToken);
                completedInviteCode = compatRecord.InviteCode;
            }
        }
        else if (!string.IsNullOrWhiteSpace(request.InviteCode))
        {
            var invite = await db.CompatibilityRecords
                .Include(c => c.InitiatorSession)
                .FirstOrDefaultAsync(c => c.InviteCode == request.InviteCode.Trim().ToUpperInvariant(), cancellationToken);

            if (invite is not null && invite.PartnerSessionId is null && invite.InitiatorSessionId != session.Id && invite.InitiatorSession is not null)
            {
                var initScores = JsonSerializer.Deserialize<AssessmentScores>(invite.InitiatorSession.ScoresJson) ?? new AssessmentScores();
                var analysis = CompatibilityEngine.Analyze(invite.InitiatorSession, session, initScores, scores);

                invite.PartnerSessionId = session.Id;
                invite.OverallScore = analysis.Score;
                invite.RelationArchetype = analysis.Archetype;
                invite.SummaryJson = JsonSerializer.Serialize(new { analysis.FreeSummary, analysis.SparkPoints });
                invite.CompletedAt = DateTimeOffset.UtcNow;

                await db.SaveChangesAsync(cancellationToken);
                completedInviteCode = invite.InviteCode;
            }
        }

        var preview = reportGenerator.BuildPersonalPreview(session, scores, PersonalPriceCents);
        preview.BundlePriceCents = BundlePriceCents;

        return Ok(new
        {
            shareCode = session.ShareCode,
            completedInviteCode,
            report = preview
        });
    }

    [HttpGet("{shareCode}")]
    public async Task<ActionResult<PersonalReportPreview>> GetByShareCode(string shareCode, CancellationToken cancellationToken)
    {
        var code = shareCode.Trim().ToUpperInvariant();
        var session = await db.TestSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ShareCode == code, cancellationToken);

        if (session is null)
        {
            return NotFound(new { message = "未找到该测评记录" });
        }

        var scores = JsonSerializer.Deserialize<AssessmentScores>(session.ScoresJson) ?? new AssessmentScores();
        var preview = reportGenerator.BuildPersonalPreview(session, scores, PersonalPriceCents);
        preview.BundlePriceCents = BundlePriceCents;
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);

        var isPaid = await entitlements.IsPersonalMbtiUnlockedAsync(session.ShareCode, visitorToken, cancellationToken);

        if (isPaid)
        {
            preview.IsUnlocked = true;
            preview.FullReport = reportGenerator.BuildPersonalFull(session, scores);
        }

        return Ok(preview);
    }

    [HttpGet("my")]
    public async Task<ActionResult<object>> GetMyRecords(CancellationToken cancellationToken)
    {
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var ent = await entitlements.GetSnapshotAsync(visitorToken, cancellationToken);

        var paidPersonalTargets = await db.Orders.AsNoTracking()
            .Where(o => (o.ProductType == ProductType.PersonalDeepReport || o.ProductType == ProductType.PersonalPlusCoupleBundle) &&
                        o.Status == OrderStatus.Paid &&
                        o.VisitorToken == visitorToken)
            .Select(o => o.TargetId)
            .ToListAsync(cancellationToken);

        var paidCompatTargets = await db.Orders.AsNoTracking()
            .Where(o => o.ProductType == ProductType.CoupleCompatibilityReport && o.Status == OrderStatus.Paid)
            .Select(o => o.TargetId)
            .ToListAsync(cancellationToken);

        var paidAttachmentTargets = await db.Orders.AsNoTracking()
            .Where(o => o.ProductType == ProductType.AttachmentDeepReport &&
                        o.Status == OrderStatus.Paid &&
                        o.VisitorToken == visitorToken)
            .Select(o => o.TargetId)
            .ToListAsync(cancellationToken);

        var paidPersonalSet = paidPersonalTargets.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var paidCompatSet = paidCompatTargets.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var paidAttachmentSet = paidAttachmentTargets.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var sessions = await db.TestSessions.AsNoTracking()
            .Where(s => s.VisitorToken == visitorToken)
            .OrderByDescending(s => s.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        var assessmentItems = sessions.Select(s =>
        {
            var profile = MbtiCatalog.GetProfile(s.ResultType);
            var parsedScores = JsonSerializer.Deserialize<AssessmentScores>(s.ScoresJson) ?? new AssessmentScores();
            var tier = parsedScores.Tier ?? PsychometricScoringService.EvaluateTier(
                s.ResultType,
                s.IdentityVariant,
                parsedScores,
                !string.Equals(s.QuestionnaireCode, "quick_28", StringComparison.OrdinalIgnoreCase));
            return new MyAssessmentItemDto(
                s.ShareCode,
                s.Nickname,
                s.QuestionnaireCode,
                $"{s.ResultType}-{s.IdentityVariant}",
                profile.Title,
                profile.Group,
                ent.HasActivePass || paidPersonalSet.Contains(s.ShareCode),
                s.CreatedAt,
                tier.TierBadge,
                tier.IntegrationIndex);
        }).ToList();

        var sessionIds = sessions.Select(s => s.Id).ToHashSet();
        var compatList = await db.CompatibilityRecords.AsNoTracking()
            .Include(c => c.InitiatorSession)
            .Include(c => c.PartnerSession)
            .Where(c => sessionIds.Contains(c.InitiatorSessionId) || (c.PartnerSessionId != null && sessionIds.Contains(c.PartnerSessionId.Value)))
            .OrderByDescending(c => c.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        var compatItems = compatList.Select(c =>
        {
            var partnerSide = sessionIds.Contains(c.InitiatorSessionId) ? c.PartnerSession : c.InitiatorSession;
            return new
            {
                inviteCode = c.InviteCode,
                isCompleted = c.PartnerSessionId is not null,
                isUnlocked = paidCompatSet.Contains(c.InviteCode),
                initiatorLabel = c.InitiatorSession is null ? "-" : $"{(string.IsNullOrWhiteSpace(c.InitiatorSession.Nickname) ? c.InitiatorSession.ResultType : c.InitiatorSession.Nickname)} ({c.InitiatorSession.ResultType})",
                partnerLabel = c.PartnerSession is null ? null : $"{(string.IsNullOrWhiteSpace(c.PartnerSession.Nickname) ? c.PartnerSession.ResultType : c.PartnerSession.Nickname)} ({c.PartnerSession.ResultType})",
                otherTypeCode = partnerSide?.ResultType,
                relationTag = c.RelationTag,
                overallScore = c.OverallScore,
                relationArchetype = c.RelationArchetype,
                createdAt = c.CreatedAt
            };
        }).ToList();

        var attachmentList = await db.AttachmentSessions.AsNoTracking()
            .Where(a => a.VisitorToken == visitorToken)
            .OrderByDescending(a => a.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        var attachmentItems = attachmentList.Select(a => new
        {
            shareCode = a.ShareCode,
            nickname = a.Nickname,
            attachmentStyle = a.AttachmentStyle,
            styleName = a.AttachmentStyle switch
            {
                "Secure" => "安全依恋型",
                "Anxious" => "焦虑痴迷型",
                "Avoidant" => "疏离回避型",
                _ => "恐惧回避型"
            },
            anxietyScore = a.AnxietyScore,
            avoidanceScore = a.AvoidanceScore,
            primaryLoveLanguage = a.PrimaryLoveLanguage,
            isUnlocked = ent.HasActivePass || paidAttachmentSet.Contains(a.ShareCode),
            createdAt = a.CreatedAt
        }).ToList();

        // 计算 16 型好友收集星图（包含自己已测 + 好友合盘点亮）
        var litTypeCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in sessions)
        {
            litTypeCounts[s.ResultType] = litTypeCounts.GetValueOrDefault(s.ResultType, 0) + 1;
        }
        foreach (var c in compatList.Where(x => x.PartnerSessionId is not null))
        {
            var other = sessionIds.Contains(c.InitiatorSessionId) ? c.PartnerSession : c.InitiatorSession;
            if (other is not null && !string.IsNullOrWhiteSpace(other.ResultType))
            {
                litTypeCounts[other.ResultType] = litTypeCounts.GetValueOrDefault(other.ResultType, 0) + 1;
            }
        }

        var missingTypes = MbtiCatalog.Types.Keys
            .Where(t => !litTypeCounts.ContainsKey(t))
            .Take(3)
            .ToList();

        var constellation = new
        {
            litTypes = litTypeCounts.Select(kv => new { typeCode = kv.Key, count = kv.Value }).ToList(),
            litCount = litTypeCounts.Count,
            totalTypes = 16,
            missingRecommended = missingTypes,
            completedFriendsCount = compatList.Count(c => c.PartnerSessionId is not null)
        };

        var latestMbti = sessions.FirstOrDefault();
        var latestAtt = attachmentList.FirstOrDefault();
        var dailyCard = DailyCardGenerator.Generate(
            latestMbti?.ResultType,
            latestMbti?.IdentityVariant,
            latestAtt?.AttachmentStyle,
            DateOnly.FromDateTime(DateTime.Now));

        var orders = await db.Orders.AsNoTracking()
            .Where(o => o.VisitorToken == visitorToken)
            .OrderByDescending(o => o.CreatedAt)
            .Take(20)
            .Select(o => new MyOrderItemDto(
                o.OrderNo,
                o.ProductType,
                o.TargetId,
                o.AmountCents,
                o.Status,
                o.RecoveryPin,
                o.CreatedAt,
                o.PaidAt))
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            assessments = assessmentItems,
            compatibilities = compatItems,
            attachmentSessions = attachmentItems,
            constellation,
            dailyCard,
            entitlements = new
            {
                hasActivePass = ent.HasActivePass,
                passExpiresAt = ent.PassExpiresAt,
                remainingCoupleVouchers = ent.RemainingCoupleVouchers,
                strategistRemaining = ent.StrategistRemaining,
                boundAccountKey = ent.BoundAccountKey
            },
            orders
        });
    }

    [HttpGet("{shareCode}/ai-followups")]
    public async Task<ActionResult<AiFollowUpStatusResponse>> GetAiFollowUps(
        string shareCode,
        CancellationToken cancellationToken)
    {
        var code = shareCode.Trim().ToUpperInvariant();
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);

        var session = await db.TestSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ShareCode == code, cancellationToken);

        if (session is null)
        {
            return NotFound(new { message = "未找到该测评记录" });
        }

        var isPaid = await IsPersonalReportUnlockedAsync(code, visitorToken, cancellationToken);
        if (!isPaid)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "请先启封个人深度长卷后再查看定制洞察信与追问" });
        }

        var records = await db.AiFollowUps
            .Where(x => x.ShareCode == code && x.VisitorToken == visitorToken)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var letterRecord = records.FirstOrDefault(x => x.Question == PersonalLetterMarker);
        if (letterRecord is null)
        {
            var scores = JsonSerializer.Deserialize<AssessmentScores>(session.ScoresJson) ?? new AssessmentScores();
            var generated = await aiInsightService.GeneratePersonalLetterAsync(session, scores, cancellationToken);

            letterRecord = new AiFollowUp
            {
                ShareCode = code,
                VisitorToken = visitorToken,
                Question = PersonalLetterMarker,
                Answer = generated.Content,
                IsFallback = generated.IsFallback,
                CreatedAt = DateTimeOffset.UtcNow
            };
            db.AiFollowUps.Add(letterRecord);
            await db.SaveChangesAsync(cancellationToken);
        }

        var history = records
            .Where(x => x.Question != PersonalLetterMarker)
            .Select(x => new AiFollowUpItemDto(x.Id, x.Question, x.Answer, x.IsFallback, x.CreatedAt))
            .ToList();

        return Ok(new AiFollowUpStatusResponse(
            letterRecord.Answer,
            letterRecord.IsFallback,
            MaxAiFollowUps,
            Math.Max(0, MaxAiFollowUps - history.Count),
            history));
    }

    [HttpPost("{shareCode}/ai-followups")]
    public async Task<ActionResult<object>> AskAiFollowUp(
        string shareCode,
        [FromBody] AskAiFollowUpRequest request,
        CancellationToken cancellationToken)
    {
        var code = shareCode.Trim().ToUpperInvariant();
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var question = request.Question?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(question))
        {
            return BadRequest(new { message = "请输入你想咨询的具体问题" });
        }

        if (question.Length > 200)
        {
            return BadRequest(new { message = "问题字数请控制在 200 字以内" });
        }

        var session = await db.TestSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.ShareCode == code, cancellationToken);

        if (session is null)
        {
            return NotFound(new { message = "未找到该测评记录" });
        }

        var isPaid = await IsPersonalReportUnlockedAsync(code, visitorToken, cancellationToken);
        if (!isPaid)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "请先启封个人深度长卷后再使用 AI 参谋追问" });
        }

        var usedCount = await db.AiFollowUps.CountAsync(
            x => x.ShareCode == code && x.VisitorToken == visitorToken && x.Question != PersonalLetterMarker,
            cancellationToken);

        if (usedCount >= MaxAiFollowUps)
        {
            return BadRequest(new { message = $"本卷宗免费赠送的 {MaxAiFollowUps} 次参谋追问已全部使用" });
        }

        var scores = JsonSerializer.Deserialize<AssessmentScores>(session.ScoresJson) ?? new AssessmentScores();
        var reply = await aiInsightService.AnswerFollowUpAsync(session, scores, question, cancellationToken);

        var item = new AiFollowUp
        {
            ShareCode = code,
            VisitorToken = visitorToken,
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
            remainingQuestions = Math.Max(0, MaxAiFollowUps - (usedCount + 1))
        });
    }

    private Task<bool> IsPersonalReportUnlockedAsync(string shareCode, string visitorToken, CancellationToken cancellationToken)
        => entitlements.IsPersonalMbtiUnlockedAsync(shareCode, visitorToken, cancellationToken);
}
