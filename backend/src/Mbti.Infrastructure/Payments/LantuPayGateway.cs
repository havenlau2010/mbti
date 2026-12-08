using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Domain.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Mbti.Infrastructure.Payments;

public class LantuPayGateway(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : IPaymentGateway
{
    private static readonly string[] LantuNotifyCoreFields =
    [
        "code",
        "mch_id",
        "order_no",
        "out_trade_no",
        "pay_no",
        "timestamp",
        "total_fee"
    ];

    private string MchId => configuration["Payment:Lantu:MchId"] ?? string.Empty;
    private string MerchantKey => configuration["Payment:Lantu:MerchantKey"] ?? string.Empty;
    private string NotifyUrl => configuration["Payment:Lantu:NotifyUrl"] ?? string.Empty;
    private string ReturnUrl => configuration["Payment:Lantu:ReturnUrl"] ?? string.Empty;

    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(MchId) ||
            string.IsNullOrWhiteSpace(MerchantKey) ||
            string.IsNullOrWhiteSpace(NotifyUrl))
        {
            throw new InvalidOperationException("蓝兔支付配置不完整，请检查 Payment:Lantu 环境变量（MchId / MerchantKey / NotifyUrl）");
        }

        var isH5 = order.PayChannel is PayChannel.WeChatH5 or PayChannel.LantuWxH5;
        var endpoint = isH5 ? "https://api.ltzf.cn/api/wxpay/jump_h5" : "https://api.ltzf.cn/api/wxpay/native";
        var totalFee = (order.AmountCents / 100.0m).ToString("0.00", CultureInfo.InvariantCulture);
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var bodyDesc = order.ProductType switch
        {
            ProductType.PersonalPlusCoupleBundle => "心镜 · 个人深度长卷+双人合盘券组合包",
            ProductType.CoupleCompatibilityReport => "心镜 · 双人合盘深度说明书",
            _ => "心镜 · 个人荣格八维深度长卷"
        };

        var signFields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["mch_id"] = MchId,
            ["out_trade_no"] = order.OrderNo,
            ["total_fee"] = totalFee,
            ["body"] = bodyDesc,
            ["timestamp"] = timestamp,
            ["notify_url"] = NotifyUrl
        };

        var sign = ComputeSign(signFields, MerchantKey);
        var formFields = new Dictionary<string, string>(signFields)
        {
            ["sign"] = sign
        };
        if (isH5 && !string.IsNullOrWhiteSpace(ReturnUrl))
        {
            formFields["return_url"] = ReturnUrl;
        }

        var client = httpClientFactory.CreateClient();
        using var content = new FormUrlEncodedContent(formFields);
        using var response = await client.PostAsync(endpoint, content, cancellationToken);
        var respText = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"蓝兔支付下单失败 ({(int)response.StatusCode}): {respText}");
        }

        using var doc = JsonDocument.Parse(respText);
        var root = doc.RootElement;
        var code = root.TryGetProperty("code", out var codeEl) ? codeEl.GetInt32() : -1;
        if (code != 0)
        {
            var msg = root.TryGetProperty("msg", out var msgEl) ? msgEl.GetString() : respText;
            throw new InvalidOperationException($"蓝兔支付下单返回异常：{msg}");
        }

        string? codeUrl = null;
        string? h5Url = null;

        if (root.TryGetProperty("data", out var dataEl))
        {
            if (dataEl.ValueKind == JsonValueKind.String)
            {
                h5Url = dataEl.GetString();
            }
            else if (dataEl.ValueKind == JsonValueKind.Object)
            {
                codeUrl = TryGetString(dataEl, "code_url")
                    ?? TryGetString(dataEl, "QRcode_url")
                    ?? TryGetString(dataEl, "qrcode_url");
                h5Url = TryGetString(dataEl, "h5_url")
                    ?? TryGetString(dataEl, "url");
            }
        }

        return new PaymentIntentResult
        {
            OrderNo = order.OrderNo,
            Provider = "Lantu",
            Channel = order.PayChannel,
            AmountCents = order.AmountCents,
            PayHint = isH5 ? "正在跳转微信收银台..." : "请使用微信扫一扫下方二维码完成支付",
            SupportsMockPay = false,
            CodeUrl = codeUrl,
            H5Url = h5Url
        };
    }

    public Task<WeChatPayNotifyPayload?> VerifyAndParseWeChatNotifyAsync(
        string rawBody,
        IDictionary<string, string> headers,
        CancellationToken cancellationToken = default)
        => Task.FromResult<WeChatPayNotifyPayload?>(null);

    public Task<LantuPayNotifyPayload?> VerifyAndParseLantuNotifyAsync(
        IDictionary<string, string> formFields,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(MerchantKey) || formFields.Count == 0)
        {
            return Task.FromResult<LantuPayNotifyPayload?>(null);
        }

        if (!formFields.TryGetValue("sign", out var providedSign) || string.IsNullOrWhiteSpace(providedSign))
        {
            return Task.FromResult<LantuPayNotifyPayload?>(null);
        }

        if (!formFields.TryGetValue("out_trade_no", out var outTradeNo) || string.IsNullOrWhiteSpace(outTradeNo) ||
            !formFields.TryGetValue("total_fee", out var totalFeeStr) || string.IsNullOrWhiteSpace(totalFeeStr) ||
            !formFields.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
        {
            return Task.FromResult<LantuPayNotifyPayload?>(null);
        }

        if (!string.IsNullOrWhiteSpace(MchId) &&
            formFields.TryGetValue("mch_id", out var notifyMchId) &&
            !string.Equals(notifyMchId, MchId, StringComparison.Ordinal))
        {
            return Task.FromResult<LantuPayNotifyPayload?>(null);
        }

        var allFields = new Dictionary<string, string>(StringComparer.Ordinal);
        var coreFields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var kv in formFields)
        {
            if (string.Equals(kv.Key, "sign", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(kv.Value))
            {
                continue;
            }
            allFields[kv.Key] = kv.Value;
            if (Array.Exists(LantuNotifyCoreFields, f => string.Equals(f, kv.Key, StringComparison.Ordinal)))
            {
                coreFields[kv.Key] = kv.Value;
            }
        }

        var signAll = ComputeSign(allFields, MerchantKey);
        var signCore = ComputeSign(coreFields, MerchantKey);
        var normalizedProvided = providedSign.Trim().ToUpperInvariant();

        if (!string.Equals(normalizedProvided, signAll, StringComparison.Ordinal) &&
            !string.Equals(normalizedProvided, signCore, StringComparison.Ordinal))
        {
            return Task.FromResult<LantuPayNotifyPayload?>(null);
        }

        if (!decimal.TryParse(totalFeeStr, NumberStyles.Number, CultureInfo.InvariantCulture, out var feeYuan))
        {
            return Task.FromResult<LantuPayNotifyPayload?>(null);
        }

        var totalCents = (int)Math.Round(feeYuan * 100m, MidpointRounding.AwayFromZero);
        formFields.TryGetValue("order_no", out var orderNo);
        formFields.TryGetValue("pay_no", out var payNo);

        return Task.FromResult<LantuPayNotifyPayload?>(new LantuPayNotifyPayload(
            outTradeNo.Trim(),
            orderNo?.Trim() ?? string.Empty,
            payNo?.Trim() ?? string.Empty,
            code.Trim(),
            totalCents));
    }

    public static string ComputeSign(IReadOnlyDictionary<string, string> fields, string merchantKey)
    {
        var sorted = fields
            .Where(kv => !string.Equals(kv.Key, "sign", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(kv.Value))
            .OrderBy(kv => kv.Key, StringComparer.Ordinal);

        var sb = new StringBuilder();
        foreach (var kv in sorted)
        {
            if (sb.Length > 0) sb.Append('&');
            sb.Append(kv.Key).Append('=').Append(kv.Value);
        }
        sb.Append("&key=").Append(merchantKey);

        var hashBytes = MD5.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(hashBytes);
    }

    private static string? TryGetString(JsonElement el, string propName)
        => el.TryGetProperty(propName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
}
