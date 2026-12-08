using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Models;
using Mbti.Infrastructure.Ai;
using Mbti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Mbti.Tests;

public class V15GrowthFlywheelTests
{
    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    [Fact]
    public void AttachmentEngine_ScoresAllFourQuadrantsAndFiveLoveLanguages()
    {
        // 高焦虑（ANX 正向选5，反向选1）+ 低回避（AVO 正向选1，反向选5）=> Anxious（焦虑痴迷型）
        var answers = AttachmentEngine.Questions.Select(q =>
        {
            int val = q.Dimension switch
            {
                "ANX" => q.Direction >= 0 ? 5 : 1,
                "AVO" => q.Direction >= 0 ? 1 : 5,
                "Words" => 5,
                _ => 2
            };
            return new QuestionAnswerItem { QuestionId = q.Id, Value = val };
        }).ToList();

        var scores = AttachmentEngine.Score(answers);

        Assert.Equal("Anxious", scores.StyleCode);
        Assert.True(scores.AnxietyScore >= 80);
        Assert.True(scores.AvoidanceScore <= 20);
        Assert.Equal("Words", scores.LoveLanguages.First().Code);

        var session = new AttachmentSession { ShareCode = "ATT001", Nickname = "星辰" };
        var mbti = new TestSession { ShareCode = "MBTI01", ResultType = "INFP", IdentityVariant = "T" };

        var full = AttachmentEngine.BuildFull(session, scores, mbti);
        Assert.Contains("INFP-T", full.CrossHeadline);
        Assert.Equal(4, full.Chapters.Count);
    }

    [Fact]
    public async Task StrategistAiFallback_ReturnsStructuredThreeStyleReplies()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Ai:ApiKey"] = "" })
            .Build();

        var service = new OpenAiCompatibleInsightService(new StubHttpClientFactory(), config);
        var result = await service.AnalyzeChatScenarioAsync(
            "MBTI INFP-T",
            "伴侣（INTJ-A）",
            "对方发了一句：算了，随你便吧，我先睡了");

        Assert.True(result.IsFallback);
        Assert.False(string.IsNullOrWhiteSpace(result.Subtext));
        Assert.False(string.IsNullOrWhiteSpace(result.GentleReply));
        Assert.False(string.IsNullOrWhiteSpace(result.BoundaryReply));
        Assert.False(string.IsNullOrWhiteSpace(result.PlayfulReply));
    }

    [Fact]
    public void DailyCardGenerator_IsDeterministicPerDayAndType()
    {
        var d1 = new DateOnly(2026, 12, 8);
        var d2 = new DateOnly(2026, 12, 9);

        var c1a = DailyCardGenerator.Generate("INFJ", "T", "Anxious", d1);
        var c1b = DailyCardGenerator.Generate("INFJ", "T", "Anxious", d1);
        var c2 = DailyCardGenerator.Generate("INFJ", "T", "Anxious", d2);

        Assert.Equal(c1a, c1b);
        Assert.NotEqual(c1a.DateLabel, c2.DateLabel);
        Assert.Equal("INFJ-T", c1a.TypeBadge);
    }

    [Fact]
    public void AllAccessPass30Days_GrantsVouchersAndStrategistQuota()
    {
        var vouchers = EntitlementCalculator.ComputeCoupleVouchersRemaining(
            bundlePaidCount: 1,
            passPaidCount: 1,
            usedVouchers: 2);
        // 1*2 + 1*3 - 2 = 3
        Assert.Equal(3, vouchers);

        var (total, used, remaining) = EntitlementCalculator.ComputeStrategistQuota(
            pack20PaidCount: 1,
            activePassCount: 1,
            usedSessionsCount: 5);
        // 2 + 20 + 60 = 82, remaining = 77
        Assert.Equal(82, total);
        Assert.Equal(5, used);
        Assert.Equal(77, remaining);
    }

    [Fact]
    public async Task Sqlite_DateTimeOffset_OrderByAndLegacyFormat_WorksWithoutException()
    {
        var options = new DbContextOptionsBuilder<MbtiDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        await using var db = new MbtiDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();

        var t1 = new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);
        var t2 = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

        db.TestSessions.AddRange(
            new TestSession { ShareCode = "ORD00001", VisitorToken = "v_ord", ResultType = "INFJ", IdentityVariant = "T", CreatedAt = t1 },
            new TestSession { ShareCode = "ORD00002", VisitorToken = "v_ord", ResultType = "ENTP", IdentityVariant = "A", CreatedAt = t2 });
        await db.SaveChangesAsync();

        // 模拟旧库格式文本写入
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO TestSessions (Id, ShareCode, VisitorToken, QuestionnaireCode, AnswersJson, ResultType, IdentityVariant, ScoresJson, CreatedAt) VALUES ('11111111-1111-1111-1111-111111111111', 'ORD00000', 'v_ord', 'quick_28', '[]', 'INTJ', 'A', {0}, '2026-12-06 09:00:00+00:00');",
            "{}");

        var latest = await db.TestSessions
            .AsNoTracking()
            .Where(s => s.VisitorToken == "v_ord")
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync();

        var orderedAll = await db.TestSessions
            .AsNoTracking()
            .Where(s => s.VisitorToken == "v_ord")
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        Assert.NotNull(latest);
        Assert.Equal("ORD00002", latest!.ShareCode);
        Assert.Equal(3, orderedAll.Count);
        Assert.Equal("ORD00000", orderedAll.Last().ShareCode);
    }
}
