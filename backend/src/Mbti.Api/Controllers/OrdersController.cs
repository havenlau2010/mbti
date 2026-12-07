using Mbti.Api.Contracts;
using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Domain.Interfaces;
using Mbti.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController(
    MbtiDbContext db,
    IPaymentGateway paymentGateway,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<object>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var targetCode = request.TargetId.Trim().ToUpperInvariant();
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);

        if (request.ProductType == ProductType.PersonalDeepReport)
        {
            var exists = await db.TestSessions.AnyAsync(s => s.ShareCode == targetCode, cancellationToken);
            if (!exists) return NotFound(new { message = "测评记录不存在" });
        }
        else
        {
            var compat = await db.CompatibilityRecords.FirstOrDefaultAsync(c => c.InviteCode == targetCode, cancellationToken);
            if (compat is null || compat.PartnerSessionId is null)
            {
                return BadRequest(new { message = "双人合盘尚未完成配对，请先完成好友配对" });
            }
        }

        var alreadyPaid = await db.Orders.FirstOrDefaultAsync(
            o => o.ProductType == request.ProductType &&
                 o.TargetId == targetCode &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        if (alreadyPaid is not null)
        {
            return Ok(new
            {
                orderNo = alreadyPaid.OrderNo,
                status = alreadyPaid.Status,
                amountCents = alreadyPaid.AmountCents,
                recoveryPin = alreadyPaid.RecoveryPin,
                alreadyUnlocked = true
            });
        }

        var priceCents = request.ProductType == ProductType.PersonalDeepReport
            ? configuration.GetValue("Pricing:PersonalDeepReportCents", 1990)
            : configuration.GetValue("Pricing:CoupleCompatibilityReportCents", 990);

        var order = new Order
        {
            OrderNo = $"MP{DateTime.UtcNow:yyyyMMddHHmmss}{ApiHelpers.GenerateCode(4)}",
            VisitorToken = visitorToken,
            ProductType = request.ProductType,
            TargetId = targetCode,
            AmountCents = priceCents,
            Status = OrderStatus.Pending,
            PayChannel = request.PayChannel,
            RecoveryPin = ApiHelpers.GeneratePin(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        var intent = await paymentGateway.CreatePaymentIntentAsync(order, cancellationToken);

        return Ok(new
        {
            orderNo = order.OrderNo,
            status = order.Status,
            amountCents = order.AmountCents,
            intent,
            alreadyUnlocked = false
        });
    }

    [HttpPost("{orderNo}/mock-pay")]
    public async Task<ActionResult<object>> MockPay(string orderNo, CancellationToken cancellationToken)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.OrderNo == orderNo.Trim(), cancellationToken);
        if (order is null)
        {
            return NotFound(new { message = "订单不存在" });
        }

        if (order.Status != OrderStatus.Paid)
        {
            order.Status = OrderStatus.Paid;
            order.PaidAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }

        return Ok(new
        {
            orderNo = order.OrderNo,
            status = order.Status,
            productType = order.ProductType,
            targetId = order.TargetId,
            recoveryPin = order.RecoveryPin,
            paidAt = order.PaidAt
        });
    }

    [HttpPost("recover")]
    public async Task<ActionResult<object>> RecoverOrder(
        [FromBody] RecoverOrderRequest request,
        CancellationToken cancellationToken)
    {
        var orderNo = request.OrderNo.Trim();
        var pin = request.RecoveryPin.Trim();

        var order = await db.Orders.FirstOrDefaultAsync(
            o => o.OrderNo == orderNo && o.RecoveryPin == pin && o.Status == OrderStatus.Paid,
            cancellationToken);

        if (order is null)
        {
            return NotFound(new { message = "订单号或 6 位找回口令有误，或该订单尚未完成支付" });
        }

        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        order.VisitorToken = visitorToken;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            orderNo = order.OrderNo,
            productType = order.ProductType,
            targetId = order.TargetId,
            message = "已成功找回并绑定至当前浏览器"
        });
    }
}
