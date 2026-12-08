using System.Security.Cryptography;
using System.Text;
using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Models;
using Mbti.Infrastructure.Ai;
using Mbti.Infrastructure.Payments;
using Microsoft.Extensions.Configuration;

namespace Mbti.Tests;

public class P2AndPaymentTests
{
    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }

    [Fact]
    public void TemplateReport_BuildPersonalFull_HasRichContentAndWorkplaceGuide()
    {
        var generator = new TemplateReportGenerator();
        var session = new TestSession
        {
            ShareCode = "P2TEST01",
            Nickname = "清风",
            QuestionnaireCode = "pro_72",
            ResultType = "INTJ",
            IdentityVariant = "T"
        };
        var scores = new AssessmentScores
        {
            FunctionStack = ["Ni", "Te", "Fi", "Se"],
            AtypicalFunction = "Ti",
            BorderlineDimensions = ["EI"],
            Dimensions =
            [
                new DimensionPercentage { Key = "EI", LeftCode = "E", RightCode = "I", LeftPercent = 48, RightPercent = 52, DominantCode = "I", IsBorderline = true },
                new DimensionPercentage { Key = "SN", LeftCode = "S", RightCode = "N", LeftPercent = 20, RightPercent = 80, DominantCode = "N" },
                new DimensionPercentage { Key = "TF", LeftCode = "T", RightCode = "F", LeftPercent = 74, RightPercent = 26, DominantCode = "T" },
                new DimensionPercentage { Key = "JP", LeftCode = "J", RightCode = "P", LeftPercent = 72, RightPercent = 28, DominantCode = "J" },
                new DimensionPercentage { Key = "AT", LeftCode = "A", RightCode = "T", LeftPercent = 32, RightPercent = 68, DominantCode = "T" }
            ]
        };

        var full = generator.BuildPersonalFull(session, scores);
        var allText = string.Join("\n", full.Chapters.SelectMany(c => c.Paragraphs).Concat(full.Chapters.SelectMany(c => c.ActionTips)));

        Assert.Equal(5, full.Chapters.Count);
        Assert.True(allText.Length >= 2200, $"Expected >= 2200 chars, actual {allText.Length}");
        Assert.Contains("职场上下级红黑榜", allText);
        Assert.Contains("Grip Stress", allText);
        Assert.Contains("人格阶位跃迁", string.Join("\n", full.Chapters.Select(c => c.Title)));
    }

    [Fact]
    public void CompatibilityEngine_IncludesJungianAndVariantDynamics()
    {
        var sessionA = new TestSession { Nickname = "知夏", ResultType = "INFP", IdentityVariant = "T" };
        var sessionB = new TestSession { Nickname = "星河", ResultType = "ENFJ", IdentityVariant = "T" };
        var scoresA = new AssessmentScores { FunctionStack = ["Fi", "Ne", "Si", "Te"] };
        var scoresB = new AssessmentScores { FunctionStack = ["Fe", "Ni", "Se", "Ti"] };

        var result = CompatibilityEngine.Analyze(sessionA, sessionB, scoresA, scoresB);

        var commText = string.Join("\n", result.CommunicationParagraphs);
        var conflictText = string.Join("\n", result.ConflictParagraphs);

        Assert.Contains("荣格八维认知碰撞", commText);
        Assert.Contains("双 -T 敏感共振", conflictText);
    }

    [Fact]
    public void WeChatPayV3Gateway_DecryptResource_RestoresPlaintextJson()
    {
        const string apiV3Key = "0123456789abcdef0123456789abcdef"; // 32 bytes
        const string nonce = "1234567890ab"; // 12 bytes
        const string associatedData = "transaction";
        const string expectedJson = "{\"out_trade_no\":\"MP202612070001\",\"transaction_id\":\"4200001\",\"trade_state\":\"SUCCESS\",\"amount\":{\"total\":2490}}";

        var keyBytes = Encoding.UTF8.GetBytes(apiV3Key);
        var nonceBytes = Encoding.UTF8.GetBytes(nonce);
        var adBytes = Encoding.UTF8.GetBytes(associatedData);
        var plainBytes = Encoding.UTF8.GetBytes(expectedJson);
        var cipherBytes = new byte[plainBytes.Length];
        var tagBytes = new byte[16];

        using (var aesGcm = new AesGcm(keyBytes, 16))
        {
            aesGcm.Encrypt(nonceBytes, plainBytes, cipherBytes, tagBytes, adBytes);
        }

        var combined = new byte[cipherBytes.Length + tagBytes.Length];
        Buffer.BlockCopy(cipherBytes, 0, combined, 0, cipherBytes.Length);
        Buffer.BlockCopy(tagBytes, 0, combined, cipherBytes.Length, tagBytes.Length);

        var actualJson = WeChatPayV3Gateway.DecryptResource(apiV3Key, nonce, associatedData, Convert.ToBase64String(combined));
        Assert.Equal(expectedJson, actualJson);
    }

    [Fact]
    public async Task OpenAiCompatibleInsightService_FallsBackGracefullyWhenApiKeyMissing()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ai:ApiKey"] = ""
            })
            .Build();

        var service = new OpenAiCompatibleInsightService(new StubHttpClientFactory(), config);
        var session = new TestSession
        {
            ShareCode = "AI000001",
            Nickname = "晚风",
            ResultType = "INFJ",
            IdentityVariant = "T"
        };
        var scores = new AssessmentScores
        {
            FunctionStack = ["Ni", "Fe", "Ti", "Se"],
            BorderlineDimensions = ["TF"]
        };

        var letter = await service.GeneratePersonalLetterAsync(session, scores);
        var answer = await service.AnswerFollowUpAsync(session, scores, "面对强势领导怎么沟通不内耗？");

        Assert.True(letter.IsFallback);
        Assert.False(string.IsNullOrWhiteSpace(letter.Content));
        Assert.Contains("INFJ-T", letter.Content);

        Assert.True(answer.IsFallback);
        Assert.False(string.IsNullOrWhiteSpace(answer.Content));
        Assert.Contains("INFJ-T", answer.Content);
    }
}
