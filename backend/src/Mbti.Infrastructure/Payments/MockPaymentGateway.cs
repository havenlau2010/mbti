using Mbti.Domain.Entities;
using Mbti.Domain.Interfaces;

namespace Mbti.Infrastructure.Payments;

public class MockPaymentGateway : IPaymentGateway
{
    public Task<PaymentIntentResult> CreatePaymentIntentAsync(Order order, CancellationToken cancellationToken = default)
    {
        // MVP 沙盒实现：预留微信支付 H5/Native 扩展位，当前返回沙盒一键支付提示
        return Task.FromResult(new PaymentIntentResult
        {
            OrderNo = order.OrderNo,
            Provider = "Mock",
            Channel = order.PayChannel,
            AmountCents = order.AmountCents,
            PayHint = "当前为 MVP 沙盒收银台，支持一键模拟支付回调解锁报告；生产环境可在此接入微信支付 V3。",
            SupportsMockPay = true
        });
    }

    public Task<WeChatPayNotifyPayload?> VerifyAndParseWeChatNotifyAsync(
        string rawBody,
        IDictionary<string, string> headers,
        CancellationToken cancellationToken = default)
        => Task.FromResult<WeChatPayNotifyPayload?>(null);

    public Task<LantuPayNotifyPayload?> VerifyAndParseLantuNotifyAsync(
        IDictionary<string, string> formFields,
        CancellationToken cancellationToken = default)
        => Task.FromResult<LantuPayNotifyPayload?>(null);
}
