using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Domain.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Mbti.Infrastructure.Payments;

public class WeChatPayV3Gateway(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : IPaymentGateway
{
    private string MchId => configuration["Payment:WeChatV3:MchId"] ?? string.Empty;
    private string AppId => configuration["Payment:WeChatV3:AppId"] ?? string.Empty;
    private string SerialNo => configuration["Payment:WeChatV3:SerialNo"] ?? string.Empty;
    private string ApiV3Key => configuration["Payment:WeChatV3:ApiV3Key"] ?? string.Empty;
    private string PrivateKeyPem => configuration["Payment:WeChatV3:PrivateKeyPem"] ?? string.Empty;
    private string NotifyUrl => configuration["Payment:WeChatV3:NotifyUrl"] ?? string.Empty;
    private string H5ClientIp => configuration["Payment:WeChatV3:H5ClientIp"] ?? "127.0.0.1";

    public async Task<PaymentIntentResult> CreatePaymentIntentAsync(Order order, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(MchId) ||
            string.IsNullOrWhiteSpace(AppId) ||
            string.IsNullOrWhiteSpace(SerialNo) ||
            string.IsNullOrWhiteSpace(PrivateKeyPem) ||
            string.IsNullOrWhiteSpace(NotifyUrl))
        {
            throw new InvalidOperationException("微信支付 V3 配置不完整，请检查 Payment:WeChatV3 环境变量");
        }

        var isH5 = order.PayChannel == PayChannel.WeChatH5;
        var urlPath = isH5 ? "/v3/pay/transactions/h5" : "/v3/pay/transactions/native";
        var description = order.ProductType switch
        {
            ProductType.PersonalPlusCoupleBundle => "心镜 · 个人深度长卷+双人合盘组合包",
            ProductType.CoupleCompatibilityReport => "心镜 · 双人合盘深度说明书",
            _ => "心镜 · 个人荣格八维深度长卷"
        };

        object payload = isH5
            ? new
            {
                appid = AppId,
                mchid = MchId,
                description,
                out_trade_no = order.OrderNo,
                notify_url = NotifyUrl,
                amount = new { total = order.AmountCents, currency = "CNY" },
                scene_info = new
                {
                    payer_client_ip = H5ClientIp,
                    h5_info = new { type = "Wap" }
                }
            }
            : new
            {
                appid = AppId,
                mchid = MchId,
                description,
                out_trade_no = order.OrderNo,
                notify_url = NotifyUrl,
                amount = new { total = order.AmountCents, currency = "CNY" }
            };

        var bodyJson = JsonSerializer.Serialize(payload);
        var authorization = BuildAuthorizationHeader("POST", urlPath, bodyJson);

        var client = httpClientFactory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"https://api.mch.weixin.qq.com{urlPath}");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.Add("User-Agent", "MindPrism-Mbti/1.0");
        request.Headers.TryAddWithoutValidation("Authorization", authorization);
        request.Content = new StringContent(bodyJson, Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request, cancellationToken);
        var respText = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"微信支付下单失败 ({(int)response.StatusCode}): {respText}");
        }

        using var doc = JsonDocument.Parse(respText);
        var codeUrl = doc.RootElement.TryGetProperty("code_url", out var cEl) ? cEl.GetString() : null;
        var h5Url = doc.RootElement.TryGetProperty("h5_url", out var hEl) ? hEl.GetString() : null;

        return new PaymentIntentResult
        {
            OrderNo = order.OrderNo,
            Provider = "WeChatV3",
            Channel = order.PayChannel,
            AmountCents = order.AmountCents,
            PayHint = isH5 ? "正在跳转微信 H5 收银台..." : "请使用微信扫一扫下方二维码完成支付",
            SupportsMockPay = false,
            CodeUrl = codeUrl,
            H5Url = h5Url
        };
    }

    public Task<WeChatPayNotifyPayload?> VerifyAndParseWeChatNotifyAsync(
        string rawBody,
        IDictionary<string, string> headers,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawBody) || string.IsNullOrWhiteSpace(ApiV3Key))
        {
            return Task.FromResult<WeChatPayNotifyPayload?>(null);
        }

        try
        {
            using var outerDoc = JsonDocument.Parse(rawBody);
            var root = outerDoc.RootElement;

            if (!root.TryGetProperty("resource", out var resource))
            {
                return Task.FromResult<WeChatPayNotifyPayload?>(null);
            }

            var nonce = resource.GetProperty("nonce").GetString() ?? string.Empty;
            var associatedData = resource.TryGetProperty("associated_data", out var ad) ? ad.GetString() ?? string.Empty : string.Empty;
            var ciphertext = resource.GetProperty("ciphertext").GetString() ?? string.Empty;

            var decryptedJson = DecryptResource(ApiV3Key, nonce, associatedData, ciphertext);
            using var innerDoc = JsonDocument.Parse(decryptedJson);
            var inner = innerDoc.RootElement;

            var outTradeNo = inner.GetProperty("out_trade_no").GetString() ?? string.Empty;
            var transactionId = inner.TryGetProperty("transaction_id", out var tid) ? tid.GetString() ?? string.Empty : string.Empty;
            var tradeState = inner.GetProperty("trade_state").GetString() ?? string.Empty;
            var totalCents = inner.GetProperty("amount").GetProperty("total").GetInt32();

            return Task.FromResult<WeChatPayNotifyPayload?>(
                new WeChatPayNotifyPayload(outTradeNo, transactionId, tradeState, totalCents));
        }
        catch
        {
            return Task.FromResult<WeChatPayNotifyPayload?>(null);
        }
    }

    public Task<LantuPayNotifyPayload?> VerifyAndParseLantuNotifyAsync(
        IDictionary<string, string> formFields,
        CancellationToken cancellationToken = default)
        => Task.FromResult<LantuPayNotifyPayload?>(null);

    public static string DecryptResource(
        string apiV3Key,
        string nonce,
        string associatedData,
        string ciphertextBase64)
    {
        var keyBytes = Encoding.UTF8.GetBytes(apiV3Key);
        var nonceBytes = Encoding.UTF8.GetBytes(nonce);
        var associatedBytes = Encoding.UTF8.GetBytes(associatedData);
        var cipherWithTag = Convert.FromBase64String(ciphertextBase64);

        const int tagSize = 16;
        if (cipherWithTag.Length < tagSize)
        {
            throw new ArgumentException("无效的微信回调密文长度");
        }

        var cipherBytes = cipherWithTag.AsSpan(0, cipherWithTag.Length - tagSize);
        var tagBytes = cipherWithTag.AsSpan(cipherWithTag.Length - tagSize, tagSize);
        var plainBytes = new byte[cipherBytes.Length];

        using var aesGcm = new AesGcm(keyBytes, tagSize);
        aesGcm.Decrypt(nonceBytes, cipherBytes, tagBytes, plainBytes, associatedBytes);
        return Encoding.UTF8.GetString(plainBytes);
    }

    private string BuildAuthorizationHeader(string method, string urlPath, string body)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var nonce = Guid.NewGuid().ToString("N");
        var message = $"{method}\n{urlPath}\n{timestamp}\n{nonce}\n{body}\n";

        using var rsa = RSA.Create();
        var normalizedPem = PrivateKeyPem.Replace("\\n", "\n");
        rsa.ImportFromPem(normalizedPem);

        var signatureBytes = rsa.SignData(
            Encoding.UTF8.GetBytes(message),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        var signature = Convert.ToBase64String(signatureBytes);

        return $"WECHATPAY2-SHA256-RSA2048 mchid=\"{MchId}\",nonce_str=\"{nonce}\",signature=\"{signature}\",timestamp=\"{timestamp}\",serial_no=\"{SerialNo}\"";
    }
}
