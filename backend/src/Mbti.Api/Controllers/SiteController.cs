using Mbti.Api.Contracts;
using Mbti.Domain.Entities;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace Mbti.Api.Controllers;

[ApiController]
[Route("api/site")]
public class SiteController(MbtiDbContext db, IConfiguration configuration) : ControllerBase
{
    private static readonly HashSet<string> AllowedClientEvents = new(StringComparer.Ordinal)
    {
        "HomeView",
        "QuizStart",
        "CheckoutOpen"
    };

    [HttpGet("config")]
    public ActionResult<object> GetConfig()
    {
        return Ok(new
        {
            icpNumber = configuration["Site:IcpNumber"] ?? string.Empty,
            supportWeChat = configuration["Site:SupportWeChat"] ?? string.Empty,
            supportEmail = configuration["Site:SupportEmail"] ?? string.Empty,
            pricing = new
            {
                personalCents = configuration.GetValue("Pricing:PersonalDeepReportCents", 1290),
                coupleCents = configuration.GetValue("Pricing:CoupleCompatibilityReportCents", 690),
                bundleCents = configuration.GetValue("Pricing:PersonalPlusCoupleBundleCents", 1690),
                attachmentCents = configuration.GetValue("Pricing:AttachmentDeepReportCents", 990),
                strategistPackCents = configuration.GetValue("Pricing:AiStrategistPack20Cents", 690),
                pass30DaysCents = configuration.GetValue("Pricing:AllAccessPass30DaysCents", 2490)
            }
        });
    }

    [HttpPost("events")]
    public async Task<ActionResult<object>> TrackEvent(
        [FromBody] TrackEventRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.EventName) || !AllowedClientEvents.Contains(request.EventName.Trim()))
        {
            return BadRequest(new { message = "不支持的埋点事件" });
        }

        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var channel = ApiHelpers.NormalizeChannel(request.Channel);

        db.FunnelEvents.Add(new FunnelEvent
        {
            VisitorToken = visitorToken,
            EventName = request.EventName.Trim(),
            Channel = channel,
            TargetId = string.IsNullOrWhiteSpace(request.TargetId) ? null : request.TargetId.Trim()[..Math.Min(request.TargetId.Trim().Length, 36)],
            CreatedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { ok = true });
    }

    [HttpPost("tickets")]
    public async Task<ActionResult<object>> CreateTicket(
        [FromBody] CreateSupportTicketRequest request,
        CancellationToken cancellationToken)
    {
        var contact = request.Contact?.Trim() ?? string.Empty;
        var content = request.Content?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(contact) || string.IsNullOrWhiteSpace(content))
        {
            return BadRequest(new { message = "请填写联系方式与具体问题描述" });
        }

        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var category = string.IsNullOrWhiteSpace(request.Category) ? "订单与报告问题" : request.Category.Trim();
        var orderNo = string.IsNullOrWhiteSpace(request.OrderNo) ? null : request.OrderNo.Trim()[..Math.Min(request.OrderNo.Trim().Length, 40)];

        var ticket = new SupportTicket
        {
            VisitorToken = visitorToken,
            OrderNo = orderNo,
            Contact = contact[..Math.Min(contact.Length, 80)],
            Category = category[..Math.Min(category.Length, 40)],
            Content = content[..Math.Min(content.Length, 1000)],
            Status = "Open",
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.SupportTickets.Add(ticket);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            ticketId = ticket.Id,
            message = "售后反馈已提交，我们将尽快为您处理"
        });
    }
}
