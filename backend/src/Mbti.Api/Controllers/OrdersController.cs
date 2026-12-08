using Mbti.Api.Contracts;
using Mbti.Api.Services;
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
    EntitlementService entitlements,
    IConfiguration configuration,
    IHostEnvironment environment) : ControllerBase
{
    [HttpGet("vouchers")]
    public async Task<ActionResult<object>> GetVouchers(CancellationToken cancellationToken)
    {
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var remaining = await entitlements.CountRemainingCoupleVouchersAsync(visitorToken, cancellationToken);
        return Ok(new { remainingCoupleVouchers = remaining });
    }

    [HttpPost]
    public async Task<ActionResult<object>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var rawTarget = string.IsNullOrWhiteSpace(request.TargetId) ? "ACCOUNT" : request.TargetId.Trim().ToUpperInvariant();
        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var channel = ApiHelpers.NormalizeChannel(request.Channel);
        var isAccountLevel = request.ProductType is ProductType.AiStrategistPack20 or ProductType.AllAccessPass30Days;
        var targetCode = isAccountLevel ? "ACCOUNT" : rawTarget;

        if (request.ProductType is ProductType.PersonalDeepReport or ProductType.PersonalPlusCoupleBundle)
        {
            var exists = await db.TestSessions.AnyAsync(s => s.ShareCode == targetCode, cancellationToken);
            if (!exists) return NotFound(new { message = "测评记录不存在" });
        }
        else if (request.ProductType == ProductType.AttachmentDeepReport)
        {
            var exists = await db.AttachmentSessions.AnyAsync(s => s.ShareCode == targetCode, cancellationToken);
            if (!exists) return NotFound(new { message = "依恋测评记录不存在" });
        }
        else if (request.ProductType == ProductType.CoupleCompatibilityReport)
        {
            var compat = await db.CompatibilityRecords.FirstOrDefaultAsync(c => c.InviteCode == targetCode, cancellationToken);
            if (compat is null || compat.PartnerSessionId is null)
            {
                return BadRequest(new { message = "双人合盘尚未完成配对，请先完成好友配对" });
            }
        }

        if (!isAccountLevel)
        {
            bool alreadyUnlocked = request.ProductType switch
            {
                ProductType.PersonalDeepReport or ProductType.PersonalPlusCoupleBundle
                    => await entitlements.IsPersonalMbtiUnlockedAsync(targetCode, visitorToken, cancellationToken),
                ProductType.AttachmentDeepReport
                    => await entitlements.IsAttachmentUnlockedAsync(targetCode, visitorToken, cancellationToken),
                ProductType.CoupleCompatibilityReport
                    => await db.Orders.AsNoTracking().AnyAsync(
                        o => o.ProductType == ProductType.CoupleCompatibilityReport &&
                             o.TargetId == targetCode &&
                             o.Status == OrderStatus.Paid,
                        cancellationToken),
                _ => false
            };

            if (alreadyUnlocked)
            {
                return Ok(new
                {
                    orderNo = "UNLOCKED",
                    status = OrderStatus.Paid,
                    amountCents = 0,
                    recoveryPin = "通票/已购",
                    alreadyUnlocked = true,
                    redeemedWithVoucher = false
                });
            }
        }

        if (request.ProductType == ProductType.CoupleCompatibilityReport)
        {
            var remainingVouchers = await entitlements.CountRemainingCoupleVouchersAsync(visitorToken, cancellationToken);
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
                    PayChannel = PayChannel.BundleVoucher,
                    RecoveryPin = ApiHelpers.GeneratePin(),
                    Channel = channel,
                    CreatedAt = DateTimeOffset.UtcNow,
                    PaidAt = DateTimeOffset.UtcNow
                };

                db.Orders.Add(voucherOrder);
                db.FunnelEvents.Add(new FunnelEvent
                {
                    VisitorToken = visitorToken,
                    EventName = "OrderPaid",
                    Channel = channel,
                    TargetId = targetCode,
                    CreatedAt = DateTimeOffset.UtcNow
                });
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
            ProductType.PersonalPlusCoupleBundle => configuration.GetValue("Pricing:PersonalPlusCoupleBundleCents", 1690),
            ProductType.CoupleCompatibilityReport => configuration.GetValue("Pricing:CoupleCompatibilityReportCents", 690),
            ProductType.AttachmentDeepReport => configuration.GetValue("Pricing:AttachmentDeepReportCents", 990),
            ProductType.AiStrategistPack20 => configuration.GetValue("Pricing:AiStrategistPack20Cents", 690),
            ProductType.AllAccessPass30Days => configuration.GetValue("Pricing:AllAccessPass30DaysCents", 2490),
            _ => configuration.GetValue("Pricing:PersonalDeepReportCents", 1290)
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
            Channel = channel,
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
            db.FunnelEvents.Add(new FunnelEvent
            {
                VisitorToken = order.VisitorToken,
                EventName = "OrderPaid",
                Channel = order.Channel ?? "direct",
                TargetId = order.TargetId,
                CreatedAt = DateTimeOffset.UtcNow
            });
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
                db.FunnelEvents.Add(new FunnelEvent
                {
                    VisitorToken = order.VisitorToken,
                    EventName = "OrderPaid",
                    Channel = order.Channel ?? "direct",
                    TargetId = order.TargetId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return Ok(new { code = "SUCCESS", message = "成功" });
    }

    [HttpPost("notify/lantu")]
    public async Task<IActionResult> LantuNotify(CancellationToken cancellationToken)
    {
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(cancellationToken);
            foreach (var kv in form)
            {
                fields[kv.Key] = kv.Value.ToString();
            }
        }
        else
        {
            using var reader = new StreamReader(Request.Body);
            var rawBody = await reader.ReadToEndAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(rawBody))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(rawBody);
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    fields[prop.Name] = prop.Value.ValueKind == System.Text.Json.JsonValueKind.String
                        ? prop.Value.GetString() ?? string.Empty
                        : prop.Value.ToString();
                }
            }
        }

        var payload = await paymentGateway.VerifyAndParseLantuNotifyAsync(fields, cancellationToken);
        if (payload is null)
        {
            return BadRequest("FAIL");
        }

        if (payload.Code == "0")
        {
            var order = await db.Orders.FirstOrDefaultAsync(
                o => o.OrderNo == payload.OutTradeNo,
                cancellationToken);

            if (order is not null && order.AmountCents == payload.TotalCents && order.Status != OrderStatus.Paid)
            {
                order.Status = OrderStatus.Paid;
                order.PaidAt = DateTimeOffset.UtcNow;
                db.FunnelEvents.Add(new FunnelEvent
                {
                    VisitorToken = order.VisitorToken,
                    EventName = "OrderPaid",
                    Channel = order.Channel ?? "direct",
                    TargetId = order.TargetId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        return Content("SUCCESS", "text/plain");
    }

    [HttpPost("redeem")]
    public async Task<ActionResult<object>> RedeemOrder(
        [FromBody] RedeemOrderRequest request,
        CancellationToken cancellationToken)
    {
        var rawCode = (request.Code ?? string.Empty).Trim().ToUpperInvariant().Replace(" ", "");
        var targetCode = (request.TargetId ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(rawCode) || string.IsNullOrWhiteSpace(targetCode))
        {
            return BadRequest(new { message = "请输入有效的兑换码" });
        }

        var visitorToken = ApiHelpers.ResolveVisitorToken(Request);
        var channel = ApiHelpers.NormalizeChannel(request.Channel);

        var redeem = await db.RedeemCodes.FirstOrDefaultAsync(r => r.Code == rawCode, cancellationToken);
        if (redeem is null)
        {
            return BadRequest(new { message = "兑换码不存在，请核对后重试" });
        }
        if (redeem.IsUsed)
        {
            return BadRequest(new { message = "该兑换码已被核销使用" });
        }

        var isPassOrAccountCode = redeem.ProductType is ProductType.AllAccessPass30Days or ProductType.AiStrategistPack20;
        if (!isPassOrAccountCode)
        {
            var isTargetPersonalMbti = request.TargetProductType is ProductType.PersonalDeepReport or ProductType.PersonalPlusCoupleBundle;
            var isTargetAttachment = request.TargetProductType == ProductType.AttachmentDeepReport;
            var isTargetCouple = request.TargetProductType == ProductType.CoupleCompatibilityReport;

            if (isTargetPersonalMbti && redeem.ProductType is not (ProductType.PersonalDeepReport or ProductType.PersonalPlusCoupleBundle))
            {
                return BadRequest(new { message = "该兑换码类型不匹配个人 MBTI 长卷" });
            }
            if (isTargetAttachment && redeem.ProductType != ProductType.AttachmentDeepReport)
            {
                return BadRequest(new { message = "该兑换码类型不匹配亲密依恋交叉卷" });
            }
            if (isTargetCouple && redeem.ProductType != ProductType.CoupleCompatibilityReport)
            {
                return BadRequest(new { message = "该兑换码类型不匹配双人合盘说明书" });
            }
            if (request.TargetProductType is ProductType.AiStrategistPack20 or ProductType.AllAccessPass30Days)
            {
                return BadRequest(new { message = "该兑换码不能用于兑换军师加油包或通票" });
            }
        }

        var finalTargetId = isPassOrAccountCode ? "ACCOUNT" : targetCode;
        if (redeem.ProductType is ProductType.PersonalDeepReport or ProductType.PersonalPlusCoupleBundle)
        {
            var exists = await db.TestSessions.AnyAsync(s => s.ShareCode == finalTargetId, cancellationToken);
            if (!exists) return NotFound(new { message = "测评记录不存在" });
        }
        else if (redeem.ProductType == ProductType.AttachmentDeepReport)
        {
            var exists = await db.AttachmentSessions.AnyAsync(s => s.ShareCode == finalTargetId, cancellationToken);
            if (!exists) return NotFound(new { message = "依恋测评记录不存在" });
        }
        else if (redeem.ProductType == ProductType.CoupleCompatibilityReport)
        {
            var compat = await db.CompatibilityRecords.FirstOrDefaultAsync(c => c.InviteCode == finalTargetId, cancellationToken);
            if (compat is null || compat.PartnerSessionId is null)
            {
                return BadRequest(new { message = "双人合盘尚未完成配对，请先完成好友配对" });
            }
        }

        var now = DateTimeOffset.UtcNow;
        var order = new Order
        {
            OrderNo = $"MPR{DateTime.UtcNow:yyyyMMddHHmmss}{ApiHelpers.GenerateCode(4)}",
            VisitorToken = visitorToken,
            ProductType = redeem.ProductType,
            TargetId = finalTargetId,
            AmountCents = 0,
            Status = OrderStatus.Paid,
            PayChannel = PayChannel.RedeemCode,
            RecoveryPin = ApiHelpers.GeneratePin(),
            Channel = channel,
            CreatedAt = now,
            PaidAt = now
        };

        redeem.IsUsed = true;
        redeem.UsedByVisitorToken = visitorToken;
        redeem.UsedTargetId = finalTargetId;
        redeem.UsedOrderNo = order.OrderNo;
        redeem.UsedAt = now;

        db.Orders.Add(order);
        db.FunnelEvents.Add(new FunnelEvent
        {
            VisitorToken = visitorToken,
            EventName = "OrderPaid",
            Channel = channel,
            TargetId = finalTargetId,
            CreatedAt = now
        });

        await db.SaveChangesAsync(cancellationToken);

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
