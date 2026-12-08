namespace Mbti.Domain.Models;

public class QuestionAnswerItem
{
    public int QuestionId { get; set; }
    public int Value { get; set; } // 1..5
}

public class DimensionPercentage
{
    public string Key { get; set; } = string.Empty; // EI, SN, TF, JP, AT
    public string LeftLabel { get; set; } = string.Empty;
    public string RightLabel { get; set; } = string.Empty;
    public string LeftCode { get; set; } = string.Empty;
    public string RightCode { get; set; } = string.Empty;
    public int LeftPercent { get; set; }
    public int RightPercent { get; set; }
    public string DominantCode { get; set; } = string.Empty;
    public bool IsBorderline { get; set; }
}

public class JungianFunctionScore
{
    public string Code { get; set; } = string.Empty; // Ni, Ne, Si, Se, Ti, Te, Fi, Fe
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty; // 主导 / 辅助 / 第三 / 劣势 / 盲点 / 阴影
    public int Score { get; set; } // 0..100
}

public class PersonalityTierEvaluation
{
    /// <summary>
    /// Awakening (一阶·破茧期) | Balanced (二阶·持衡期) | Integrated (三阶·高阶圆融)
    /// </summary>
    public string TierCode { get; set; } = "Balanced";
    public string TierBadge { get; set; } = "二阶 · 持衡期";
    public string TierSubtitle { get; set; } = string.Empty;
    public int IntegrationIndex { get; set; }
    public int AuxiliaryStrength { get; set; }
    public int InferiorBalance { get; set; }
    public int EmotionalAnchor { get; set; }
    public bool HasLoopRisk { get; set; }
    public string LoopCode { get; set; } = string.Empty;
    public string CurrentPortrait { get; set; } = string.Empty;
    public string LowTierSnapshot { get; set; } = string.Empty;
    public string HighTierSnapshot { get; set; } = string.Empty;
    public string NextStageHint { get; set; } = string.Empty;
}

public class AssessmentScores
{
    public List<DimensionPercentage> Dimensions { get; set; } = [];
    public List<string> BorderlineDimensions { get; set; } = [];
    public List<JungianFunctionScore> JungianFunctions { get; set; } = [];
    public List<string> FunctionStack { get; set; } = [];
    public string? AtypicalFunction { get; set; }
    public PersonalityTierEvaluation? Tier { get; set; }
}

public class TypeProfileSummary
{
    public string TypeCode { get; set; } = string.Empty;
    public string FullTypeCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty; // NT, NF, SJ, SP
    public string GroupName { get; set; } = string.Empty;
    public string Rarity { get; set; } = string.Empty;
    public string Motto { get; set; } = string.Empty;
    public string Overview { get; set; } = string.Empty;
    public List<string> Keywords { get; set; } = [];
    public List<string> CelebrityMatches { get; set; } = [];
    public string PrimaryColor { get; set; } = string.Empty;
}

public class ReportChapterPreview
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int EstimatedWords { get; set; }
    public string Teaser { get; set; } = string.Empty;
}

public class ReportChapterContent
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<string> Paragraphs { get; set; } = [];
    public List<string> ActionTips { get; set; } = [];
}

public class PersonalReportPreview
{
    public string ShareCode { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public string QuestionnaireCode { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsUnlocked { get; set; }
    public int UnlockPriceCents { get; set; }
    public int BundlePriceCents { get; set; } = 1690;
    public TypeProfileSummary Profile { get; set; } = new();
    public AssessmentScores Scores { get; set; } = new();
    public List<string> FreeHighlights { get; set; } = [];
    public List<ReportChapterPreview> LockedChapters { get; set; } = [];
    public PersonalReportFull? FullReport { get; set; }
}

public class PersonalReportFull
{
    public string SubtypeHeadline { get; set; } = string.Empty;
    public string BorderlineInsight { get; set; } = string.Empty;
    public List<ReportChapterContent> Chapters { get; set; } = [];
    public List<string> RecommendedCareers { get; set; } = [];
    public List<string> IdealPartnerTypes { get; set; } = [];
}

public class CompatibilityParticipant
{
    public string ShareCode { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string FullTypeCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
}

public class CompatibilityPreview
{
    public string InviteCode { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public bool IsUnlocked { get; set; }
    public int UnlockPriceCents { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public CompatibilityParticipant Initiator { get; set; } = new();
    public CompatibilityParticipant? Partner { get; set; }
    public int OverallScore { get; set; }
    public string RelationArchetype { get; set; } = string.Empty;
    public string FreeSummary { get; set; } = string.Empty;
    public List<string> FreeSparkPoints { get; set; } = [];
    public List<ReportChapterPreview> LockedChapters { get; set; } = [];
    public CompatibilityFull? FullReport { get; set; }
}

public class CompatibilityFull
{
    public string DynamicOverview { get; set; } = string.Empty;
    public List<ReportChapterContent> Chapters { get; set; } = [];
    public List<string> ConflictTriggers { get; set; } = [];
    public List<string> CoolDownScripts { get; set; } = [];
}
