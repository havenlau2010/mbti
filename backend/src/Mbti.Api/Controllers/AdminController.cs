using Mbti.Api.Contracts;
using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController(MbtiDbContext db, IConfiguration configuration) : ControllerBase
{
    private bool IsAuthorized()
    {
        var expectedKey = configuration["Admin:AccessKey"] ?? "mindprism-admin-2026";
        return Request.Headers.TryGetValue("X-Admin-Key", out var providedKey) &&
               string.Equals(providedKey.ToString().Trim(), expectedKey, StringComparison.Ordinal);
    }

    [HttpGet("overview")]
    public async Task<ActionResult<object>> GetOverview(CancellationToken cancellationToken)
    {
        if (!IsAuthorized())
        {
            return Unauthorized(new { message = "管理密钥无效或未提供" });
        }

        var todayUtcStart = new DateTimeOffset(DateTimeOffset.Now.Date, DateTimeOffset.Now.Offset).ToUniversalTime();

        var totalAssessments = await db.TestSessions.AsNoTracking().CountAsync(cancellationToken);
        var sessionDates = await db.TestSessions.AsNoTracking()
            .Select(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
        var todayAssessments = sessionDates.Count(dt => dt >= todayUtcStart);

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
                channel = o.Channel ?? "direct",
                createdAt = o.CreatedAt,
                paidAt = o.PaidAt
            })
            .ToListAsync(cancellationToken);

        var funnelDefs = new (string EventName, string Label)[]
        {
            ("HomeView", "首页访问"),
            ("QuizStart", "开始答题"),
            ("QuizComplete", "完成测评"),
            ("CheckoutOpen", "唤起收银台"),
            ("OrderPaid", "支付 / 核销成功")
        };

        var funnelGrouped = await db.FunnelEvents.AsNoTracking()
            .GroupBy(e => e.EventName)
            .Select(g => new
            {
                EventName = g.Key,
                UniqueVisitors = g.Select(x => x.VisitorToken).Distinct().Count(),
                TotalEvents = g.Count()
            })
            .ToListAsync(cancellationToken);
        var funnelMap = funnelGrouped.ToDictionary(x => x.EventName, x => x);

        var funnelStats = funnelDefs.Select(f =>
        {
            funnelMap.TryGetValue(f.EventName, out var stat);
            return new
            {
                eventName = f.EventName,
                label = f.Label,
                uniqueVisitors = stat?.UniqueVisitors ?? 0,
                totalEvents = stat?.TotalEvents ?? 0
            };
        }).ToList();

        var sessionChannels = await db.TestSessions.AsNoTracking()
            .GroupBy(s => s.Channel ?? "direct")
            .Select(g => new { Channel = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var orderChannels = await db.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.Paid)
            .GroupBy(o => o.Channel ?? "direct")
            .Select(g => new
            {
                Channel = g.Key,
                PaidOrders = g.Count(),
                RevenueCents = g.Sum(x => x.AmountCents)
            })
            .ToListAsync(cancellationToken);

        var allChannels = sessionChannels.Select(x => x.Channel)
            .Concat(orderChannels.Select(x => x.Channel))
            .Distinct()
            .ToList();
        var sChanMap = sessionChannels.ToDictionary(x => x.Channel, x => x.Count);
        var oChanMap = orderChannels.ToDictionary(x => x.Channel, x => x);

        var channelStats = allChannels.Select(ch =>
        {
            oChanMap.TryGetValue(ch, out var oc);
            return new
            {
                channel = ch,
                assessments = sChanMap.GetValueOrDefault(ch, 0),
                paidOrders = oc?.PaidOrders ?? 0,
                revenueCents = oc?.RevenueCents ?? 0
            };
        })
        .OrderByDescending(x => x.revenueCents)
        .ThenByDescending(x => x.assessments)
        .Take(20)
        .ToList();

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
            funnelStats,
            channelStats,
            typeDistribution,
            questionnaireStats,
            recentOrders,
            recentAssessments
        });
    }

    [HttpGet("redeem-codes")]
    public async Task<ActionResult<object>> GetRedeemCodes(CancellationToken cancellationToken)
    {
        if (!IsAuthorized()) return Unauthorized(new { message = "管理密钥无效或未提供" });

        var list = await db.RedeemCodes.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(100)
            .Select(x => new
            {
                id = x.Id,
                code = x.Code,
                productType = x.ProductType,
                batchNote = x.BatchNote,
                isUsed = x.IsUsed,
                usedTargetId = x.UsedTargetId,
                usedOrderNo = x.UsedOrderNo,
                createdAt = x.CreatedAt,
                usedAt = x.UsedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost("redeem-codes/generate")]
    public async Task<ActionResult<object>> GenerateRedeemCodes(
        [FromBody] GenerateRedeemCodesRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsAuthorized()) return Unauthorized(new { message = "管理密钥无效或未提供" });

        var count = Math.Clamp(request.Count, 1, 100);
        var batchNote = string.IsNullOrWhiteSpace(request.BatchNote) ? null : request.BatchNote.Trim()[..Math.Min(request.BatchNote.Trim().Length, 40)];
        var generated = new List<string>(count);
        var now = DateTimeOffset.UtcNow;

        for (int i = 0; i < count; i++)
        {
            var code = $"XJ{ApiHelpers.GenerateCode(8)}";
            db.RedeemCodes.Add(new RedeemCodeItem
            {
                Code = code,
                ProductType = request.ProductType,
                BatchNote = batchNote,
                IsUsed = false,
                CreatedAt = now
            });
            generated.Add(code);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { codes = generated });
    }

    [HttpGet("tickets")]
    public async Task<ActionResult<object>> GetTickets(CancellationToken cancellationToken)
    {
        if (!IsAuthorized()) return Unauthorized(new { message = "管理密钥无效或未提供" });

        var list = await db.SupportTickets.AsNoTracking()
            .OrderBy(x => x.Status == "Resolved")
            .ThenByDescending(x => x.CreatedAt)
            .Take(50)
            .Select(x => new
            {
                id = x.Id,
                orderNo = x.OrderNo,
                contact = x.Contact,
                category = x.Category,
                content = x.Content,
                status = x.Status,
                adminNote = x.AdminNote,
                createdAt = x.CreatedAt,
                resolvedAt = x.ResolvedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost("tickets/{id:guid}/resolve")]
    public async Task<ActionResult<object>> ResolveTicket(
        Guid id,
        [FromBody] ResolveTicketRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsAuthorized()) return Unauthorized(new { message = "管理密钥无效或未提供" });

        var ticket = await db.SupportTickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null) return NotFound(new { message = "工单不存在" });

        ticket.Status = "Resolved";
        ticket.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote) ? "已联系处理" : request.AdminNote.Trim();
        ticket.ResolvedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { ok = true });
    }
}
