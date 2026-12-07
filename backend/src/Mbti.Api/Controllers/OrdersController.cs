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
    IConfiguration configuration,
    IHostEnvironment environment) : ControllerBase
{
    [HttpGet("vouchers")]
    public async Task<ActionResult<object>> GetVouchers(CancellationToken cancellationToken)
    {
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var remaining = await CountRemainingCoupleVouchersAsync(visitorToken, cancellationToken);
        return Ok(new { remainingCoupleVouchers = remaining });
    }

    private async Task<int> CountRemainingCoupleVouchersAsync(string visitorToken, CancellationToken cancellationToken)
    {
        var bundleCount = await db.Orders.AsNoTracking().CountAsync(
            o => o.VisitorToken == visitorToken &&
                 o.ProductType == ProductType.PersonalPlusCoupleBundle &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        if (bundleCount == 0) return 0;

        var usedVouchers = await db.Orders.AsNoTracking().CountAsync(
            o => o.VisitorToken == visitorToken &&
                 o.ProductType == ProductType.CoupleCompatibilityReport &&
                 o.Status == OrderStatus.Paid &&
                 o.AmountCents == 0,
            cancellationToken);

        return Math.Max(0, bundleCount * 2 - usedVouchers);
    }

    [HttpPost]
    public async Task<ActionResult<object>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var targetCode = request.TargetId.Trim().ToUpperInvariant();
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var isPersonalProduct = request.ProductType is ProductType.PersonalDeepReport or ProductType.PersonalPlusCoupleBundle;

        if (isPersonalProduct)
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
            o => (isPersonalProduct
                    ? (o.ProductType == ProductType.PersonalDeepReport || o.ProductType == ProductType.PersonalPlusCoupleBundle)
                    : o.ProductType == ProductType.CoupleCompatibilityReport) &&
                 o.TargetId == targetCode &&
                 o.Status == OrderStatus.Paid &&
                 (!isPersonalProduct || o.VisitorToken == visitorToken),
            cancellationToken);

        if (alreadyPaid is not null)
        {
            return Ok(new
            {
                orderNo = alreadyPaid.OrderNo,
                status = alreadyPaid.Status,
                amountCents = alreadyPaid.AmountCents,
                recoveryPin = alreadyPaid.RecoveryPin,
                alreadyUnlocked = true,
                redeemedWithVoucher = false
            });
        }

        if (request.ProductType == ProductType.CoupleCompatibilityReport)
        {
            var remainingVouchers = await CountRemainingCoupleVouchersAsync(visitorToken, cancellationToken);
            if (remainingVouchers > 0)
            {
                var voucherOrder = new Order
                {
                    OrderNo = $"MPV{DateTime.UtcNow:yyyyMMddHHmmss}{ApiHelpers.GenerateCode(4)}",
                    VisitorToken = visitorToken,
                    ProductType = ProductType.CoupleCompatibilityReport,
                    TargetId = targetCode,
                    AmountCents = 0,
                    Status = OrderStatus.Paid,
                    PayChannel = PayChannel.Mock,
                    RecoveryPin = ApiHelpers.GeneratePin(),
                    CreatedAt = DateTimeOffset.UtcNow,
                    PaidAt = DateTimeOffset.UtcNow
                };

                db.Orders.Add(voucherOrder);
                await db.SaveChangesAsync(cancellationToken);

                return Ok(new
                {
                    orderNo = voucherOrder.OrderNo,
                    status = voucherOrder.Status,
                    amountCents = 0,
                    recoveryPin = voucherOrder.RecoveryPin,
                    alreadyUnlocked = true,
                    redeemedWithVoucher = true
                });
            }
        }

        var priceCents = request.ProductType switch
        {
            ProductType.PersonalPlusCoupleBundle => configuration.GetValue("Pricing:PersonalPlusCoupleBundleCents", 2490),
            ProductType.CoupleCompatibilityReport => configuration.GetValue("Pricing:CoupleCompatibilityReportCents", 990),
            _ => configuration.GetValue("Pricing:PersonalDeepReportCents", 1990)
        };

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
        var sandboxEnabled = configuration.GetValue("Payment:EnableSandbox", environment.IsDevelopment());
        if (!sandboxEnabled)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "当前环境已关闭沙盒模拟支付，请使用正式支付通道" });
        }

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

    [HttpGet("{orderNo}/status")]
    public async Task<ActionResult<object>> GetOrderStatus(string orderNo, CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderNo == orderNo.Trim(), cancellationToken);

        if (order is null)
        {
            return NotFound(new { message = "订单不存在" });
        }

        return Ok(new
        {
            orderNo = order.OrderNo,
            status = order.Status,
            productType = order.ProductType,
            targetId = order.TargetId,
            amountCents = order.AmountCents,
            recoveryPin = order.Status == OrderStatus.Paid ? order.RecoveryPin : null,
            paidAt = order.PaidAt
        });
    }

    [HttpPost("notify/wechat")]
    public async Task<ActionResult<object>> WeChatNotify(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync(cancellationToken);
        var headers = Request.Headers.ToDictionary(
            h => h.Key,
            h => h.Value.ToString(),
            StringComparer.OrdinalIgnoreCase);

        var payload = await paymentGateway.VerifyAndParseWeChatNotifyAsync(rawBody, headers, cancellationToken);
        if (payload is null)
        {
            return BadRequest(new { code = "FAIL", message = "验签或解密失败" });
        }

        if (string.Equals(payload.TradeState, "SUCCESS", StringComparison.OrdinalIgnoreCase))
        {
            var order = await db.Orders.FirstOrDefaultAsync(
                o => o.OrderNo == payload.OutTradeNo,
                cancellationToken);

            if (order is not null && order.AmountCents == payload.TotalCents && order.Status != OrderStatus.Paid)
            {
                order.Status = OrderStatus.Paid;
                order.PaidAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return Ok(new { code = "SUCCESS", message = "成功" });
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
