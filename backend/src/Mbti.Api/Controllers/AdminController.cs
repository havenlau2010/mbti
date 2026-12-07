using Mbti.Domain.Enums;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController(MbtiDbContext db, IConfiguration configuration) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<ActionResult<object>> GetOverview(CancellationToken cancellationToken)
    {
        var expectedKey = configuration["Admin:AccessKey"] ?? "mindprism-admin-2026";
        if (!Request.Headers.TryGetValue("X-Admin-Key", out var providedKey) ||
            !string.Equals(providedKey.ToString().Trim(), expectedKey, StringComparison.Ordinal))
        {
            return Unauthorized(new { message = "管理密钥无效或未提供" });
        }

        var todayUtcStart = new DateTimeOffset(DateTimeOffset.Now.Date, DateTimeOffset.Now.Offset).ToUniversalTime();

        var totalAssessments = await db.TestSessions.AsNoTracking().CountAsync(cancellationToken);
        var todayAssessments = await db.TestSessions.AsNoTracking()
            .CountAsync(s => s.CreatedAt >= todayUtcStart, cancellationToken);

        var totalCompatibilities = await db.CompatibilityRecords.AsNoTracking().CountAsync(cancellationToken);
        var completedCompatibilities = await db.CompatibilityRecords.AsNoTracking()
            .CountAsync(c => c.PartnerSessionId != null, cancellationToken);

        var totalOrders = await db.Orders.AsNoTracking().CountAsync(cancellationToken);
        var paidOrders = await db.Orders.AsNoTracking()
            .CountAsync(o => o.Status == OrderStatus.Paid, cancellationToken);
        var totalRevenueCents = await db.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.Paid)
            .SumAsync(o => (int?)o.AmountCents, cancellationToken) ?? 0;

        var paidPersonalCount = await db.Orders.AsNoTracking()
            .CountAsync(o => o.Status == OrderStatus.Paid && o.ProductType == ProductType.PersonalDeepReport, cancellationToken);
        var paidCompatCount = await db.Orders.AsNoTracking()
            .CountAsync(o => o.Status == OrderStatus.Paid && o.ProductType == ProductType.CoupleCompatibilityReport, cancellationToken);

        var personalConversionRate = totalAssessments == 0
            ? 0.0
            : Math.Round((double)paidPersonalCount / totalAssessments * 100.0, 1);

        var compatConversionRate = completedCompatibilities == 0
            ? 0.0
            : Math.Round((double)paidCompatCount / completedCompatibilities * 100.0, 1);

        var rawTypeCounts = await db.TestSessions.AsNoTracking()
            .GroupBy(s => s.ResultType)
            .Select(g => new { TypeCode = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToListAsync(cancellationToken);

        var typeDistribution = rawTypeCounts.Select(x => new
        {
            typeCode = x.TypeCode,
            count = x.Count,
            percentage = totalAssessments == 0 ? 0.0 : Math.Round((double)x.Count / totalAssessments * 100.0, 1)
        }).ToList();

        var questionnaires = await db.Questionnaires.AsNoTracking()
            .Select(q => new { q.Code, q.Title })
            .ToListAsync(cancellationToken);

        var qCountList = await db.TestSessions.AsNoTracking()
            .GroupBy(s => s.QuestionnaireCode)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var qCountMap = qCountList.ToDictionary(x => x.Code, x => x.Count);

        var questionnaireStats = questionnaires.Select(q => new
        {
            code = q.Code,
            title = q.Title,
            count = qCountMap.GetValueOrDefault(q.Code, 0)
        }).ToList();

        var recentOrders = await db.Orders.AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Take(20)
            .Select(o => new
            {
                orderNo = o.OrderNo,
                productType = o.ProductType,
                targetId = o.TargetId,
                amountCents = o.AmountCents,
                status = o.Status,
                payChannel = o.PayChannel,
                createdAt = o.CreatedAt,
                paidAt = o.PaidAt
            })
            .ToListAsync(cancellationToken);

        var recentSessionsRaw = await db.TestSessions.AsNoTracking()
            .OrderByDescending(s => s.CreatedAt)
            .Take(15)
            .Select(s => new
            {
                s.ShareCode,
                s.Nickname,
                s.QuestionnaireCode,
                s.ResultType,
                s.IdentityVariant,
                s.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var recentAssessments = recentSessionsRaw.Select(s => new
        {
            shareCode = s.ShareCode,
            nickname = s.Nickname,
            questionnaireCode = s.QuestionnaireCode,
            fullTypeCode = $"{s.ResultType}-{s.IdentityVariant}",
            createdAt = s.CreatedAt
        }).ToList();

        return Ok(new
        {
            totalAssessments,
            todayAssessments,
            totalCompatibilities,
            completedCompatibilities,
            totalOrders,
            paidOrders,
            totalRevenueCents,
            personalConversionRate,
            compatConversionRate,
            typeDistribution,
            questionnaireStats,
            recentOrders,
            recentAssessments
        });
    }
}
