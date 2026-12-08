using Mbti.Domain.Enums;

namespace Mbti.Domain.Entities;

public class Questionnaire
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int EstimatedMinutes { get; set; }
    public int QuestionCount { get; set; }
    public bool IncludesJungianFunctions { get; set; }
    public List<Question> Questions { get; set; } = [];
}

public class Question
{
    public int Id { get; set; }
    public int QuestionnaireId { get; set; }
    public Questionnaire? Questionnaire { get; set; }
    public int OrderIndex { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public string? ScenarioTag { get; set; }
    /// <summary>
    /// EI, SN, TF, JP, AT, Ni, Ne, Si, Se, Ti, Te, Fi, Fe
    /// </summary>
    public string Dimension { get; set; } = string.Empty;
    /// <summary>
    /// +1 表示同意倾向于维度首字母(E/S/T/J/A 或对应八维功能)；-1 表示同意倾向于对立极(I/N/F/P/T)
    /// </summary>
    public int Direction { get; set; } = 1;
    public double Weight { get; set; } = 1.0;
}

public class TestSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ShareCode { get; set; } = string.Empty;
    public string VisitorToken { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public string QuestionnaireCode { get; set; } = string.Empty;
    public string AnswersJson { get; set; } = "[]";
    public string ResultType { get; set; } = string.Empty;
    public string IdentityVariant { get; set; } = "A";
    public string ScoresJson { get; set; } = "{}";
    public string? Channel { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class CompatibilityRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string InviteCode { get; set; } = string.Empty;
    public Guid InitiatorSessionId { get; set; }
    public TestSession? InitiatorSession { get; set; }
    public Guid? PartnerSessionId { get; set; }
    public TestSession? PartnerSession { get; set; }
    public int OverallScore { get; set; }
    public string RelationArchetype { get; set; } = string.Empty;
    public string? RelationTag { get; set; }
    public string SummaryJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedAt { get; set; }
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OrderNo { get; set; } = string.Empty;
    public string VisitorToken { get; set; } = string.Empty;
    public ProductType ProductType { get; set; }
    public string TargetId { get; set; } = string.Empty;
    public int AmountCents { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public PayChannel PayChannel { get; set; } = PayChannel.Mock;
    public string RecoveryPin { get; set; } = string.Empty;
    public string? Channel { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PaidAt { get; set; }
}

public class AiFollowUp
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ShareCode { get; set; } = string.Empty;
    public string VisitorToken { get; set; } = string.Empty;
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public bool IsFallback { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class RedeemCodeItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public ProductType ProductType { get; set; }
    public string? BatchNote { get; set; }
    public bool IsUsed { get; set; }
    public string? UsedByVisitorToken { get; set; }
    public string? UsedTargetId { get; set; }
    public string? UsedOrderNo { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UsedAt { get; set; }
}

public class SupportTicket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string VisitorToken { get; set; } = string.Empty;
    public string? OrderNo { get; set; }
    public string Contact { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Status { get; set; } = "Open";
    public string? AdminNote { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ResolvedAt { get; set; }
}

public class FunnelEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string VisitorToken { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public string? Channel { get; set; }
    public string? TargetId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class UserPasskey
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string AccountKey { get; set; } = string.Empty;
    public string Salt { get; set; } = string.Empty;
    public string PinHash { get; set; } = string.Empty;
    public string PrimaryVisitorToken { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastLoginAt { get; set; } = DateTimeOffset.UtcNow;
}

public class AttachmentSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ShareCode { get; set; } = string.Empty;
    public string VisitorToken { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public string AnswersJson { get; set; } = "[]";
    public string AttachmentStyle { get; set; } = string.Empty;
    public int AnxietyScore { get; set; }
    public int AvoidanceScore { get; set; }
    public string PrimaryLoveLanguage { get; set; } = string.Empty;
    public string ScoresJson { get; set; } = "{}";
    public string? LinkedMbtiShareCode { get; set; }
    public string? Channel { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class StrategistSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string VisitorToken { get; set; } = string.Empty;
    public string? MyProfileSummary { get; set; }
    public string? OpponentLabel { get; set; }
    public string? OpponentMbti { get; set; }
    public string Scenario { get; set; } = string.Empty;
    public string AnalysisJson { get; set; } = "{}";
    public bool IsFallback { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
