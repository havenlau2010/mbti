using Mbti.Domain.Entities;
using Mbti.Domain.Enums;
using Mbti.Domain.Models;

namespace Mbti.Domain.Interfaces;

public interface IReportGenerator
{
    PersonalReportPreview BuildPersonalPreview(TestSession session, AssessmentScores scores, int unlockPriceCents);
    PersonalReportFull BuildPersonalFull(TestSession session, AssessmentScores scores);
    CompatibilityPreview BuildCompatibilityPreview(
        CompatibilityRecord record,
        TestSession initiator,
        TestSession? partner,
        AssessmentScores initiatorScores,
        AssessmentScores? partnerScores,
        int unlockPriceCents);
    CompatibilityFull BuildCompatibilityFull(
        CompatibilityRecord record,
        TestSession initiator,
        TestSession partner,
        AssessmentScores initiatorScores,
        AssessmentScores partnerScores);
}

public class PaymentIntentResult
{
    public string OrderNo { get; set; } = string.Empty;
    public string Provider { get; set; } = "Mock";
    public PayChannel Channel { get; set; }
    public int AmountCents { get; set; }
    public string PayHint { get; set; } = string.Empty;
    public bool SupportsMockPay { get; set; } = true;
    public string? CodeUrl { get; set; }
    public string? H5Url { get; set; }
}

public record WeChatPayNotifyPayload(
    string OutTradeNo,
    string TransactionId,
    string TradeState,
    int TotalCents);

public record LantuPayNotifyPayload(
    string OutTradeNo,
    string OrderNo,
    string PayNo,
    string Code,
    int TotalCents);

public interface IPaymentGateway
{
    Task<PaymentIntentResult> CreatePaymentIntentAsync(Order order, CancellationToken cancellationToken = default);
    Task<WeChatPayNotifyPayload?> VerifyAndParseWeChatNotifyAsync(
        string rawBody,
        IDictionary<string, string> headers,
        CancellationToken cancellationToken = default);
    Task<LantuPayNotifyPayload?> VerifyAndParseLantuNotifyAsync(
        IDictionary<string, string> formFields,
        CancellationToken cancellationToken = default);
}

public record AiInsightReply(string Content, bool IsFallback, string ModelName);

public record StrategistAnalysisResult(
    string Subtext,
    string GentleReply,
    string BoundaryReply,
    string PlayfulReply,
    string ActionTip,
    bool IsFallback,
    string ModelName);

public interface IAiInsightService
{
    Task<AiInsightReply> GeneratePersonalLetterAsync(
        TestSession session,
        AssessmentScores scores,
        CancellationToken cancellationToken = default);

    Task<AiInsightReply> AnswerFollowUpAsync(
        TestSession session,
        AssessmentScores scores,
        string question,
        CancellationToken cancellationToken = default);

    Task<AiInsightReply> AnswerCoupleFollowUpAsync(
        CompatibilityRecord record,
        TestSession initiator,
        TestSession partner,
        AssessmentScores initiatorScores,
        AssessmentScores partnerScores,
        string question,
        CancellationToken cancellationToken = default);

    Task<StrategistAnalysisResult> AnalyzeChatScenarioAsync(
        string myProfileSummary,
        string opponentSummary,
        string scenario,
        CancellationToken cancellationToken = default);
}
