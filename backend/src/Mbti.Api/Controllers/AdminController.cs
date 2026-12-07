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

        var sessions = await db.TestSessions
            .AsNoTracking()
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

        var compatibilities = await db.CompatibilityRecords
            .AsNoTracking()
            .Select(c => new
            {
                c.PartnerSessionId
            })
            .ToListAsync(cancellationToken);

        var orders = await db.Orders
            .AsNoTracking()
            .Select(o => new
            {
                o.OrderNo,
                o.ProductType,
                o.TargetId,
                o.AmountCents,
                o.Status,
                o.PayChannel,
                o.CreatedAt,
                o.PaidAt
            })
            .ToListAsync(cancellationToken);

        var questionnaires = await db.Questionnaires
            .AsNoTracking()
            .Select(q => new { q.Code, q.Title })
            .ToListAsync(cancellationToken);

        var todayLocal = DateTimeOffset.Now.Date;
        var totalAssessments = sessions.Count;
        var todayAssessments = sessions.Count(s => s.CreatedAt.ToLocalTime().Date == todayLocal);

        var totalCompatibilities = compatibilities.Count;
        var completedCompatibilities = compatibilities.Count(c => c.PartnerSessionId != null);

        var totalOrders = orders.Count;
        var paidOrdersList = orders.Where(o => o.Status == OrderStatus.Paid).ToList();
        var paidOrders = paidOrdersList.Count;
        var totalRevenueCents = paidOrdersList.Sum(o => o.AmountCents);

        var paidPersonalCount = paidOrdersList.Count(o => o.ProductType == ProductType.PersonalDeepReport);
        var paidCompatCount = paidOrdersList.Count(o => o.ProductType == ProductType.CoupleCompatibilityReport);

        var personalConversionRate = totalAssessments == 0
            ? 0.0
            : Math.Round((double)paidPersonalCount / totalAssessments * 100.0, 1);

        var compatConversionRate = completedCompatibilities == 0
            ? 0.0
            : Math.Round((double)paidCompatCount / completedCompatibilities * 100.0, 1);

        var typeDistribution = sessions
            .GroupBy(s => s.ResultType)
            .Select(g => new
            {
                typeCode = g.Key,
                count = g.Count(),
                percentage = totalAssessments == 0 ? 0.0 : Math.Round((double)g.Count() / totalAssessments * 100.0, 1)
            })
            .OrderByDescending(x => x.count)
            .ToList();

        var qCountMap = sessions
            .GroupBy(s => s.QuestionnaireCode)
            .ToDictionary(g => g.Key, g => g.Count());

        var questionnaireStats = questionnaires.Select(q => new
        {
            code = q.Code,
            title = q.Title,
            count = qCountMap.GetValueOrDefault(q.Code, 0)
        }).ToList();

        var recentOrders = orders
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
            .ToList();

        var recentAssessments = sessions
            .OrderByDescending(s => s.CreatedAt)
            .Take(15)
            .Select(s => new
            {
                shareCode = s.ShareCode,
                nickname = s.Nickname,
                questionnaireCode = s.QuestionnaireCode,
                fullTypeCode = $"{s.ResultType}-{s.IdentityVariant}",
                createdAt = s.CreatedAt
            })
            .ToList();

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
