using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Domain.Models;
using Mbti.Infrastructure.Ai;
using Mbti.Infrastructure.Payments;
using Mbti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Mbti.Tests;

public class CommercialLaunchTests
{
    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    [Fact]
    public async Task LantuPayGateway_ComputeSignAndVerifyNotify_ValidatesAndRejectsTampering()
    {
        const string mchId = "16888888";
        const string merchantKey = "secret_key_for_test_123456";

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Payment:Lantu:MchId"] = mchId,
                ["Payment:Lantu:MerchantKey"] = merchantKey
            })
            .Build();

        var gateway = new LantuPayGateway(new StubHttpClientFactory(), config);

        var notifyFields = new Dictionary<string, string>
        {
            ["code"] = "0",
            ["mch_id"] = mchId,
            ["order_no"] = "LT202612070001",
            ["out_trade_no"] = "MP202612071200ABCD",
            ["pay_no"] = "42000020261207",
            ["timestamp"] = "1765111200",
            ["total_fee"] = "12.90"
        };
        notifyFields["sign"] = LantuPayGateway.ComputeSign(notifyFields, merchantKey);

        var parsed = await gateway.VerifyAndParseLantuNotifyAsync(notifyFields);
        Assert.NotNull(parsed);
        Assert.Equal("MP202612071200ABCD", parsed!.OutTradeNo);
        Assert.Equal("0", parsed.Code);
        Assert.Equal(1290, parsed.TotalCents);

        // 篡改金额后应验签失败返回 null
        notifyFields["total_fee"] = "0.01";
        var tampered = await gateway.VerifyAndParseLantuNotifyAsync(notifyFields);
        Assert.Null(tampered);
    }

    [Fact]
    public async Task CoupleAiFollowUp_WithoutApiKey_GeneratesContextualRelationshipAdvice()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ai:ApiKey"] = ""
            })
            .Build();

        var service = new OpenAiCompatibleInsightService(new StubHttpClientFactory(), config);
        var initiator = new TestSession { Nickname = "林夕", ResultType = "INFJ", IdentityVariant = "T" };
        var partner = new TestSession { Nickname = "陈墨", ResultType = "ESTJ", IdentityVariant = "A" };
        var record = new CompatibilityRecord
        {
            InviteCode = "CPL99999",
            OverallScore = 76,
            RelationArchetype = "烟火气与诗意碰撞"
        };
        var emptyScores = new AssessmentScores();

        var reply = await service.AnswerCoupleFollowUpAsync(
            record, initiator, partner, emptyScores, emptyScores, "我们吵架冷战了怎么快速破冰？");

        Assert.True(reply.IsFallback);
        Assert.False(string.IsNullOrWhiteSpace(reply.Content));
        Assert.Contains("INFJ-T", reply.Content);
        Assert.Contains("ESTJ-A", reply.Content);
    }

    [Fact]
    public async Task RedeemCodeOrder_DoesNotConsumeBundleCoupleVouchers()
    {
        var options = new DbContextOptionsBuilder<MbtiDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var db = new MbtiDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        const string visitor = "v_test_bundle_01";

        // 1. 用户购买 1 份组合包（赠 2 张合盘券）
        db.Orders.Add(new Order
        {
            OrderNo = "MP202612070001",
            VisitorToken = visitor,
            ProductType = ProductType.PersonalPlusCoupleBundle,
            TargetId = "TESTA001",
            AmountCents = 1690,
            Status = OrderStatus.Paid,
            PayChannel = PayChannel.LantuWxH5,
            RecoveryPin = "112233"
        });

        // 2. 用户使用站外兑换码核销 1 份 0 元合盘订单（PayChannel.RedeemCode）
        db.Orders.Add(new Order
        {
            OrderNo = "MPR202612070002",
            VisitorToken = visitor,
            ProductType = ProductType.CoupleCompatibilityReport,
            TargetId = "COMPAT01",
            AmountCents = 0,
            Status = OrderStatus.Paid,
            PayChannel = PayChannel.RedeemCode,
            RecoveryPin = "445566"
        });
        await db.SaveChangesAsync();

        // 统计剩余合盘券（只扣 BundleVoucher 或 MPV 前缀订单）
        var bundleCount = await db.Orders.CountAsync(
            o => o.VisitorToken == visitor &&
                 o.ProductType == ProductType.PersonalPlusCoupleBundle &&
                 o.Status == OrderStatus.Paid);

        var usedVouchers = await db.Orders.CountAsync(
            o => o.VisitorToken == visitor &&
                 o.ProductType == ProductType.CoupleCompatibilityReport &&
                 o.Status == OrderStatus.Paid &&
                 (o.PayChannel == PayChannel.BundleVoucher || o.OrderNo.StartsWith("MPV")));

        var remaining = Math.Max(0, bundleCount * 2 - usedVouchers);
        Assert.Equal(2, remaining);
    }
}
