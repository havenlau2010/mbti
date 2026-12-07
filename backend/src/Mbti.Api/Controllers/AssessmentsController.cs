using System.Security.Cryptography;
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
}

[ApiController]
[Route("api/assessments")]
public class AssessmentsController(
    MbtiDbContext db,
    PsychometricScoringService scoringService,
    IReportGenerator reportGenerator,
    IConfiguration configuration) : ControllerBase
{
    private int PersonalPriceCents => configuration.GetValue("Pricing:PersonalDeepReportCents", 1990);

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
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.TestSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);

        string? completedInviteCode = null;
        if (!string.IsNullOrWhiteSpace(request.InviteCode))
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

        var isPaid = await db.Orders.AsNoTracking().AnyAsync(
            o => o.ProductType == ProductType.PersonalDeepReport &&
                 o.TargetId == session.ShareCode &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        if (isPaid)
        {
            preview.IsUnlocked = true;
            preview.FullReport = reportGenerator.BuildPersonalFull(session, scores);
        }

        return Ok(preview);
    }

    [HttpGet("my")]
    public async Task<ActionResult<MyRecordsResponse>> GetMyRecords(CancellationToken cancellationToken)
    {
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);

        var paidPersonalTargets = await db.Orders.AsNoTracking()
            .Where(o => o.ProductType == ProductType.PersonalDeepReport && o.Status == OrderStatus.Paid)
            .Select(o => o.TargetId)
            .ToListAsync(cancellationToken);

        var paidCompatTargets = await db.Orders.AsNoTracking()
            .Where(o => o.ProductType == ProductType.CoupleCompatibilityReport && o.Status == OrderStatus.Paid)
            .Select(o => o.TargetId)
            .ToListAsync(cancellationToken);

        var paidPersonalSet = paidPersonalTargets.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var paidCompatSet = paidCompatTargets.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var sessions = await db.TestSessions.AsNoTracking()
            .Where(s => s.VisitorToken == visitorToken)
            .OrderByDescending(s => s.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        var assessmentItems = sessions.Select(s =>
        {
            var profile = MbtiCatalog.GetProfile(s.ResultType);
            return new MyAssessmentItemDto(
                s.ShareCode,
                s.Nickname,
                s.QuestionnaireCode,
                $"{s.ResultType}-{s.IdentityVariant}",
                profile.Title,
                profile.Group,
                paidPersonalSet.Contains(s.ShareCode),
                s.CreatedAt);
        }).ToList();

        var sessionIds = sessions.Select(s => s.Id).ToHashSet();
        var compatList = await db.CompatibilityRecords.AsNoTracking()
            .Include(c => c.InitiatorSession)
            .Include(c => c.PartnerSession)
            .Where(c => sessionIds.Contains(c.InitiatorSessionId) || (c.PartnerSessionId != null && sessionIds.Contains(c.PartnerSessionId.Value)))
            .OrderByDescending(c => c.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        var compatItems = compatList.Select(c => new MyCompatibilityItemDto(
            c.InviteCode,
            c.PartnerSessionId is not null,
            paidCompatSet.Contains(c.InviteCode),
            c.InitiatorSession is null ? "-" : $"{(string.IsNullOrWhiteSpace(c.InitiatorSession.Nickname) ? c.InitiatorSession.ResultType : c.InitiatorSession.Nickname)} ({c.InitiatorSession.ResultType})",
            c.PartnerSession is null ? null : $"{(string.IsNullOrWhiteSpace(c.PartnerSession.Nickname) ? c.PartnerSession.ResultType : c.PartnerSession.Nickname)} ({c.PartnerSession.ResultType})",
            c.OverallScore,
            c.RelationArchetype,
            c.CreatedAt)).ToList();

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

        return Ok(new MyRecordsResponse(assessmentItems, compatItems, orders));
    }
}
