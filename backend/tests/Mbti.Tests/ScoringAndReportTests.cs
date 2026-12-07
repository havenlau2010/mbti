using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Models;
using Mbti.Infrastructure.Persistence;
using Mbti.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Tests;

public class ScoringAndReportTests
{
    private static async Task<MbtiDbContext> CreateInMemoryDbAsync()
    {
        var options = new DbContextOptionsBuilder<MbtiDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        var db = new MbtiDbContext(options);
        await db.Database.OpenConnectionAsync();
        await db.Database.EnsureCreatedAsync();
        await QuestionnaireSeeder.SeedAsync(db);
        return db;
    }

    [Fact]
    public async Task Seeder_CreatesQuick28AndPro72Questionnaires()
    {
        await using var db = await CreateInMemoryDbAsync();
        var quick = await db.Questionnaires.Include(q => q.Questions).FirstOrDefaultAsync(q => q.Code == "quick_28");
        var pro = await db.Questionnaires.Include(q => q.Questions).FirstOrDefaultAsync(q => q.Code == "pro_72");

        Assert.NotNull(quick);
        Assert.NotNull(pro);
        Assert.Equal(28, quick!.Questions.Count);
        Assert.Equal(72, pro!.Questions.Count);
    }

    [Fact]
    public async Task Scoring_ExtremeAnswers_ProducesExpectedMbtiType()
    {
        await using var db = await CreateInMemoryDbAsync();
        var quick = await db.Questionnaires.Include(q => q.Questions).FirstAsync(q => q.Code == "quick_28");
        var scoring = new PsychometricScoringService();

        // 目标测出 INTJ-A：I(dir=-1同意5, dir=+1不同意1), N(dir=-1同意5, dir=+1不同意1), T(dir=+1同意5), J(dir=+1同意5), A(dir=+1同意5)
        var answers = quick.Questions.Select(q =>
        {
            bool wantLeftPole = q.Dimension switch
            {
                "EI" => false, // I
                "SN" => false, // N
                "TF" => true,  // T
                "JP" => true,  // J
                "AT" => true,  // A
                _ => true
            };

            int val = (wantLeftPole ? q.Direction == 1 : q.Direction == -1) ? 5 : 1;
            return new QuestionAnswerItem { QuestionId = q.Id, Value = val };
        }).ToList();

        var (type, variant, scores) = scoring.Score(quick, answers);

        Assert.Equal("INTJ", type);
        Assert.Equal("A", variant);
        Assert.Equal(8, scores.JungianFunctions.Count);
        Assert.All(scores.JungianFunctions, f => Assert.InRange(f.Score, 15, 98));
        Assert.Empty(scores.BorderlineDimensions);
    }

    [Fact]
    public async Task Scoring_NeutralAnswers_IdentifiesBorderlineDimensions()
    {
        await using var db = await CreateInMemoryDbAsync();
        var pro = await db.Questionnaires.Include(q => q.Questions).FirstAsync(q => q.Code == "pro_72");
        var scoring = new PsychometricScoringService();

        // 全选 3（中立）应触发四维全部处于临界摇摆区间
        var answers = pro.Questions
            .Select(q => new QuestionAnswerItem { QuestionId = q.Id, Value = 3 })
            .ToList();

        var (_, _, scores) = scoring.Score(pro, answers);

        Assert.Equal(4, scores.BorderlineDimensions.Count);
    }

    [Fact]
    public void PreviewReport_NeverExposesFullReportContent()
    {
        var generator = new TemplateReportGenerator();
        var session = new TestSession
        {
            ShareCode = "TEST1234",
            QuestionnaireCode = "pro_72",
            ResultType = "INFJ",
            IdentityVariant = "T"
        };
        var scores = new AssessmentScores
        {
            FunctionStack = ["Ni", "Fe", "Ti", "Se"],
            AtypicalFunction = "Ne",
            Dimensions =
            [
                new DimensionPercentage { Key = "EI", LeftCode = "E", RightCode = "I", LeftPercent = 30, RightPercent = 70, DominantCode = "I" },
                new DimensionPercentage { Key = "SN", LeftCode = "S", RightCode = "N", LeftPercent = 25, RightPercent = 75, DominantCode = "N" },
                new DimensionPercentage { Key = "TF", LeftCode = "T", RightCode = "F", LeftPercent = 40, RightPercent = 60, DominantCode = "F" },
                new DimensionPercentage { Key = "JP", LeftCode = "J", RightCode = "P", LeftPercent = 68, RightPercent = 32, DominantCode = "J" },
                new DimensionPercentage { Key = "AT", LeftCode = "A", RightCode = "T", LeftPercent = 35, RightPercent = 65, DominantCode = "T" }
            ]
        };

        var preview = generator.BuildPersonalPreview(session, scores, 1990);

        Assert.False(preview.IsUnlocked);
        Assert.Null(preview.FullReport);
        Assert.Equal(4, preview.LockedChapters.Count);

        var full = generator.BuildPersonalFull(session, scores);
        Assert.Equal(4, full.Chapters.Count);
        Assert.NotEmpty(full.RecommendedCareers);
    }

    [Fact]
    public void CompatibilityEngine_ReturnsDeterministicScoreAndInsights()
    {
        var sessionA = new TestSession { Nickname = "林夕", ResultType = "INFJ", IdentityVariant = "T" };
        var sessionB = new TestSession { Nickname = "陈墨", ResultType = "ENTP", IdentityVariant = "A" };
        var emptyScores = new AssessmentScores();

        var result = CompatibilityEngine.Analyze(sessionA, sessionB, emptyScores, emptyScores);

        Assert.InRange(result.Score, 58, 97);
        Assert.Equal("黄金互补搭档", result.Archetype);
        Assert.Equal(3, result.SparkPoints.Count);
        Assert.NotEmpty(result.CoolDownScripts);
    }
}
