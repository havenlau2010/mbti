using Mbti.Domain.Enums;
using Mbti.Domain.Models;

namespace Mbti.Api.Contracts;

public record SubmitAssessmentRequest(
    string QuestionnaireCode,
    string? Nickname,
    string? InviteCode,
    List<QuestionAnswerItem> Answers,
    string? PairInitiatorShareCode = null,
    string? Channel = null);

public record CreateCompatibilityInviteRequest(string InitiatorShareCode);

public record PairCompatibilityRequest(string? InviteCode, string? InitiatorShareCode, string PartnerShareCode);

public record CreateOrderRequest(
    ProductType ProductType,
    string TargetId,
    PayChannel PayChannel = PayChannel.Mock,
    string? Channel = null);

public record RedeemOrderRequest(
    string Code,
    ProductType TargetProductType,
    string TargetId,
    string? Channel = null);

public record TrackEventRequest(
    string EventName,
    string? Channel = null,
    string? TargetId = null);

public record CreateSupportTicketRequest(
    string? OrderNo,
    string Contact,
    string Category,
    string Content);

public record GenerateRedeemCodesRequest(
    ProductType ProductType,
    int Count,
    string? BatchNote);

public record ResolveTicketRequest(string? AdminNote);

public record RecoverOrderRequest(string OrderNo, string RecoveryPin);

public record QuestionnaireSummaryDto(
    string Code,
    string Title,
    string Subtitle,
    string Description,
    int EstimatedMinutes,
    int QuestionCount,
    bool IncludesJungianFunctions);

public record QuestionDto(
    int Id,
    int OrderIndex,
    string? ScenarioTag,
    string Prompt);

public record QuestionnaireDetailDto(
    string Code,
    string Title,
    string Subtitle,
    string Description,
    int EstimatedMinutes,
    int QuestionCount,
    bool IncludesJungianFunctions,
    List<QuestionDto> Questions);

public record MyRecordsResponse(
    List<MyAssessmentItemDto> Assessments,
    List<MyCompatibilityItemDto> Compatibilities,
    List<MyOrderItemDto> Orders);

public record MyAssessmentItemDto(
    string ShareCode,
    string? Nickname,
    string QuestionnaireCode,
    string FullTypeCode,
    string Title,
    string Group,
    bool IsUnlocked,
    DateTimeOffset CreatedAt,
    string? TierBadge = null,
    int? IntegrationIndex = null);

public record MyCompatibilityItemDto(
    string InviteCode,
    bool IsCompleted,
    bool IsUnlocked,
    string InitiatorLabel,
    string? PartnerLabel,
    int OverallScore,
    string RelationArchetype,
    DateTimeOffset CreatedAt);

public record MyOrderItemDto(
    string OrderNo,
    ProductType ProductType,
    string TargetId,
    int AmountCents,
    OrderStatus Status,
    string RecoveryPin,
    DateTimeOffset CreatedAt,
    DateTimeOffset? PaidAt);

public record AskAiFollowUpRequest(string Question);

public record AiFollowUpItemDto(
    Guid Id,
    string Question,
    string Answer,
    bool IsFallback,
    DateTimeOffset CreatedAt);

public record AiFollowUpStatusResponse(
    string CustomLetter,
    bool LetterIsFallback,
    int MaxQuestions,
    int RemainingQuestions,
    List<AiFollowUpItemDto> History);
