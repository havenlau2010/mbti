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
    public PayChannel Channel { get; set; }
    public int AmountCents { get; set; }
    public string PayHint { get; set; } = string.Empty;
    public bool SupportsMockPay { get; set; } = true;
}

public interface IPaymentGateway
{
    Task<PaymentIntentResult> CreatePaymentIntentAsync(Order order, CancellationToken cancellationToken = default);
}
