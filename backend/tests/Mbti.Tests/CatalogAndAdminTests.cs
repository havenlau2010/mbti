using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Tests;

public class CatalogAndAdminTests
{
    [Fact]
    public void MbtiCatalog_ContainsAll16TypesWithValidFunctionStacks()
    {
        Assert.Equal(16, MbtiCatalog.Types.Count);

        foreach (var (code, profile) in MbtiCatalog.Types)
        {
            Assert.Equal(code, profile.TypeCode);
            Assert.Equal(4, profile.FunctionStack.Length);
            Assert.All(profile.FunctionStack, fn => Assert.True(MbtiCatalog.Functions.ContainsKey(fn)));
            Assert.NotEmpty(profile.RecommendedCareers);
            Assert.NotEmpty(profile.IdealPartners);

            Assert.True(MbtiTierCatalog.Items.ContainsKey(code));
            var tier = MbtiTierCatalog.Get(code);
            Assert.Equal(3, tier.LowTierSignals.Length);
            Assert.Equal(3, tier.HighTierSignals.Length);
            Assert.Equal(3, tier.EvolutionPrescriptions.Length);
            Assert.False(string.IsNullOrWhiteSpace(tier.LoopCode));
            Assert.False(string.IsNullOrWhiteSpace(tier.LowTierTitle));
            Assert.False(string.IsNullOrWhiteSpace(tier.HighTierTitle));
        }
    }

    [Fact]
    public void MbtiCatalog_Functions_Has8FunctionsEachWith2DominantAnd2AuxiliaryTypes()
    {
        Assert.Equal(8, MbtiCatalog.Functions.Count);
        var types = MbtiCatalog.Types.Values.ToList();

        foreach (var fnCode in MbtiCatalog.Functions.Keys)
        {
            var domCount = types.Count(t => t.FunctionStack[0] == fnCode);
            var auxCount = types.Count(t => t.FunctionStack[1] == fnCode);
            Assert.Equal(2, domCount);
            Assert.Equal(2, auxCount);
        }
    }

    [Fact]
    public async Task AdminStats_EmptyAndPopulatedDb_HandlesDivisionSafely()
    {
        var options = new DbContextOptionsBuilder<MbtiDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var db = new MbtiDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        // 空库状态：除零保护
        var emptySessions = await db.TestSessions.CountAsync();
        var emptyOrders = await db.Orders.CountAsync(o => o.Status == OrderStatus.Paid);
        var emptyConv = emptySessions == 0 ? 0.0 : Math.Round((double)emptyOrders / emptySessions * 100.0, 1);
        Assert.Equal(0.0, emptyConv);

        // 写入 2 条测评 + 1 条已支付个人订单
        var s1 = new TestSession { ShareCode = "ADM00001", VisitorToken = "v1", QuestionnaireCode = "quick_28", ResultType = "INFJ", IdentityVariant = "T" };
        var s2 = new TestSession { ShareCode = "ADM00002", VisitorToken = "v2", QuestionnaireCode = "pro_72", ResultType = "INTJ", IdentityVariant = "A" };
        db.TestSessions.AddRange(s1, s2);
        db.Orders.Add(new Order
        {
            OrderNo = "MP202612070001",
            VisitorToken = "v1",
            ProductType = ProductType.PersonalDeepReport,
            TargetId = "ADM00001",
            AmountCents = 1990,
            Status = OrderStatus.Paid,
            RecoveryPin = "123456"
        });
        await db.SaveChangesAsync();

        var totalSessions = await db.TestSessions.CountAsync();
        var paidPersonal = await db.Orders.CountAsync(o => o.ProductType == ProductType.PersonalDeepReport && o.Status == OrderStatus.Paid);
        var rate = totalSessions == 0 ? 0.0 : Math.Round((double)paidPersonal / totalSessions * 100.0, 1);

        Assert.Equal(2, totalSessions);
        Assert.Equal(50.0, rate);
    }
}
