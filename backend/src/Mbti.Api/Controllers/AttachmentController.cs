using System.Text.Json;
using Mbti.Api.Contracts;
using Mbti.Api.Services;
using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Models;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

public record SubmitAttachmentRequest(
    string? Nickname,
    List<QuestionAnswerItem> Answers,
    string? Channel = null);

[ApiController]
[Route("api/attachment")]
public class AttachmentController(
    MbtiDbContext db,
    EntitlementService entitlements,
    IConfiguration configuration) : ControllerBase
{
    private int AttachmentPriceCents => configuration.GetValue("Pricing:AttachmentDeepReportCents", 990);
    private int PassPriceCents => configuration.GetValue("Pricing:AllAccessPass30DaysCents", 2490);

    [HttpGet("questions")]
    public ActionResult<object> GetQuestions()
    {
        return Ok(new
        {
            code = "attachment_24",
            title = "亲密依恋类型 × 爱的五种语言 · 24 问",
            subtitle = "3 分钟照见你的亲密防御机制与核心被爱频道",
            estimatedMinutes = 3,
            questionCount = AttachmentEngine.Questions.Count,
            questions = AttachmentEngine.Questions.Select(q => new
            {
                id = q.Id,
                tag = q.Tag,
                prompt = q.Prompt
            })
        });
    }

    [HttpPost("submit")]
    public async Task<ActionResult<object>> Submit(
        [FromBody] SubmitAttachmentRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Answers is null || request.Answers.Count == 0)
        {
            return BadRequest(new { message = "请至少提交作答数据" });
        }

        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var channel = ApiHelpers.NormalizeChannel(request.Channel);
        var scores = AttachmentEngine.Score(request.Answers);

        var latestMbti = await db.TestSessions.AsNoTracking()
            .Where(s => s.VisitorToken == visitorToken)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var session = new AttachmentSession
        {
            ShareCode = ApiHelpers.GenerateCode(8),
            VisitorToken = visitorToken,
            Nickname = string.IsNullOrWhiteSpace(request.Nickname) ? null : request.Nickname.Trim()[..Math.Min(request.Nickname.Trim().Length, 24)],
            AnswersJson = JsonSerializer.Serialize(request.Answers),
            AttachmentStyle = scores.StyleCode,
            AnxietyScore = scores.AnxietyScore,
            AvoidanceScore = scores.AvoidanceScore,
            PrimaryLoveLanguage = scores.LoveLanguages.FirstOrDefault()?.Name ?? "精心时刻",
            ScoresJson = JsonSerializer.Serialize(scores),
            LinkedMbtiShareCode = latestMbti?.ShareCode,
            Channel = channel,
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.AttachmentSessions.Add(session);
        db.FunnelEvents.Add(new FunnelEvent
        {
            VisitorToken = visitorToken,
            EventName = "QuizComplete",
            Channel = channel,
            TargetId = session.ShareCode,
            CreatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        var preview = AttachmentEngine.BuildPreview(session, scores, latestMbti, AttachmentPriceCents, PassPriceCents);
        if (await entitlements.IsAttachmentUnlockedAsync(session.ShareCode, visitorToken, cancellationToken))
        {
            preview.IsUnlocked = true;
            preview.FullReport = AttachmentEngine.BuildFull(session, scores, latestMbti);
        }

        return Ok(new
        {
            shareCode = session.ShareCode,
            report = preview
        });
    }

    [HttpGet("{shareCode}")]
    public async Task<ActionResult<AttachmentReportPreview>> GetByShareCode(
        string shareCode,
        CancellationToken cancellationToken)
    {
        var code = shareCode.Trim().ToUpperInvariant();
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);

        var session = await db.AttachmentSessions
            .FirstOrDefaultAsync(s => s.ShareCode == code, cancellationToken);

        if (session is null)
        {
            return NotFound(new { message = "未找到该依恋测评记录" });
        }

        TestSession? linkedMbti = null;
        if (!string.IsNullOrWhiteSpace(session.LinkedMbtiShareCode))
        {
            linkedMbti = await db.TestSessions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.ShareCode == session.LinkedMbtiShareCode, cancellationToken);
        }
        else if (session.VisitorToken == visitorToken)
        {
            linkedMbti = await db.TestSessions.AsNoTracking()
                .Where(s => s.VisitorToken == visitorToken)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (linkedMbti is not null)
            {
                session.LinkedMbtiShareCode = linkedMbti.ShareCode;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        var scores = JsonSerializer.Deserialize<AttachmentScores>(session.ScoresJson) ?? new AttachmentScores();
        var preview = AttachmentEngine.BuildPreview(session, scores, linkedMbti, AttachmentPriceCents, PassPriceCents);

        if (await entitlements.IsAttachmentUnlockedAsync(session.ShareCode, visitorToken, cancellationToken))
        {
            preview.IsUnlocked = true;
            preview.FullReport = AttachmentEngine.BuildFull(session, scores, linkedMbti);
        }

        return Ok(preview);
    }
}
