using Mbti.Domain.Entities;
using Mbti.Domain.Interfaces;
using Mbti.Domain.Models;

namespace Mbti.Application.Services;

public class TemplateReportGenerator : IReportGenerator
{
    public PersonalReportPreview BuildPersonalPreview(TestSession session, AssessmentScores scores, int unlockPriceCents)
    {
        var profile = MbtiCatalog.GetProfile(session.ResultType);
        var fullCode = $"{profile.TypeCode}-{session.IdentityVariant}";

        return new PersonalReportPreview
        {
            ShareCode = session.ShareCode,
            Nickname = session.Nickname,
            QuestionnaireCode = session.QuestionnaireCode,
            CreatedAt = session.CreatedAt,
            IsUnlocked = false,
            UnlockPriceCents = unlockPriceCents,
            Profile = new TypeProfileSummary
            {
                TypeCode = profile.TypeCode,
                FullTypeCode = fullCode,
                Title = profile.Title,
                Group = profile.Group,
                GroupName = profile.GroupName,
                Rarity = profile.Rarity,
                Motto = profile.Motto,
                Overview = profile.Overview,
                Keywords = profile.Keywords.ToList(),
                CelebrityMatches = profile.CelebrityMatches.ToList(),
                PrimaryColor = profile.PrimaryColor
            },
            Scores = scores,
            FreeHighlights = profile.FreeHighlights.ToList(),
            LockedChapters =
            [
                new ReportChapterPreview
                {
                    Key = "subtype_at",
                    Title = $"深度亚型剖析：{fullCode} 的双重面具与压力反应",
                    EstimatedWords = 680,
                    Teaser = session.IdentityVariant == "A"
                        ? "同样是这个人格，你的果断（-A）特质让你避开了80%的同类内耗，但也隐藏了一个容易忽视的盲区..."
                        : "同样是这个人格，你的敏感（-T）特质放大了你的共情与追求极致，也解释了你深夜反复复盘的真正原因..."
                },
                new ReportChapterPreview
                {
                    Key = "jungian_stack",
                    Title = $"荣格八维认知栈精解：{string.Join(" → ", scores.FunctionStack)} 实战密码",
                    EstimatedWords = 920,
                    Teaser = scores.AtypicalFunction is not null
                        ? $"你的阴影功能 {scores.AtypicalFunction} 意外高达同龄人前列，这让你呈现出非典型的高阶复合特征..."
                        : $"你的主导功能 {scores.FunctionStack[0]} 与劣势功能 {scores.FunctionStack[3]} 正在暗中拉扯你的日常决策..."
                },
                new ReportChapterPreview
                {
                    Key = "career_wealth",
                    Title = "高契合赛道、职场避坑指南与天赋变现路径",
                    EstimatedWords = 750,
                    Teaser = $"为什么有些「{profile.RecommendedCareers.FirstOrDefault()}」做得风生水起，而有些同类型却每天消耗殆尽？关键在于..."
                },
                new ReportChapterPreview
                {
                    Key = "intimacy_growth",
                    Title = "亲密关系说明书、相处雷区与 30 天突破清单",
                    EstimatedWords = 810,
                    Teaser = $"你最容易被 {string.Join(" / ", profile.IdealPartners)} 吸引，却也常常在关系推进到第三个月时卡在同一个死结..."
                }
            ],
            FullReport = null
        };
    }

    public PersonalReportFull BuildPersonalFull(TestSession session, AssessmentScores scores)
    {
        var profile = MbtiCatalog.GetProfile(session.ResultType);
        var fullCode = $"{profile.TypeCode}-{session.IdentityVariant}";
        var isAssertive = session.IdentityVariant == "A";

        var subtypeHeadline = isAssertive
            ? $"{fullCode}（果断自信型）：内核稳健的「破局者」"
            : $"{fullCode}（敏感进取型）：追求极致的「精雕者」";

        var atParagraphs = isAssertive
            ? new List<string>
            {
                $"作为 {fullCode}，你的情绪稳定性（-A 维度）高于大多数同类。面对外界质疑或突发变动时，你很少陷入漫长的自我怀疑，而是倾向于迅速剥离情绪、寻找可控变量。",
                "这种特质的红利在于抗压与恢复速度极快，但潜在风险是「过度自信带来的共情钝感」——有时你以为自己已经翻篇了，身边敏感的伙伴或伴侣其实还在消化那次摩擦。"
            }
            : new List<string>
            {
                $"作为 {fullCode}，你的敏感进取（-T 维度）赋予了你极高的自我觉察力与细节警觉度。你很难满足于「凑合就行」，总能比别人更早嗅到风险与不完美。",
                "需要注意的是，-T 维度在疲惫期容易演变为「反刍思维」（深夜反复回放白天说过的一句话）。把「我是不是不够好」切换成「这件事客观上哪里可以微调」，能为你省下大量精神内耗。"
            };

        var borderlineInsight = BuildBorderlineInsight(scores, profile);

        var domCode = scores.FunctionStack.ElementAtOrDefault(0) ?? "Ni";
        var auxCode = scores.FunctionStack.ElementAtOrDefault(1) ?? "Te";
        var infCode = scores.FunctionStack.ElementAtOrDefault(3) ?? "Se";
        var blindCode = PsychometricScoringService.GetBlindSpotCode(profile.FunctionStack);

        var domMeta = MbtiCatalog.Functions[domCode];
        var auxMeta = MbtiCatalog.Functions[auxCode];
        var infMeta = MbtiCatalog.Functions[infCode];
        var blindMeta = MbtiCatalog.Functions[blindCode];

        var jungianParagraphs = new List<string>
        {
            $"【主导引擎 · {domMeta.Code} {domMeta.Name}】{domMeta.DominantDesc}",
            $"【辅助平衡 · {auxMeta.Code} {auxMeta.Name}】{auxMeta.AuxiliaryDesc}",
            $"【劣势短板 · {infMeta.Code} {infMeta.Name}】{infMeta.InferiorDesc}",
            $"【盲点警示 · {blindMeta.Code} {blindMeta.Name}】{blindMeta.BlindSpotDesc}"
        };

        if (!string.IsNullOrEmpty(scores.AtypicalFunction) &&
            MbtiCatalog.Functions.TryGetValue(scores.AtypicalFunction, out var atypicalMeta))
        {
            jungianParagraphs.Add(
                $"【非典型高分亮眼信号 · {atypicalMeta.Code} {atypicalMeta.Name}】本次测评显示，虽然 {atypicalMeta.Code} 并非 {profile.TypeCode} 的传统前四位功能，但你的实测得分依然突出。这通常意味着你在后天成长或职业训练中刻意打磨出了跨界能力，让你兼具原生优势与「{atypicalMeta.ShortTitle}」的复合竞争力。");
        }

        return new PersonalReportFull
        {
            SubtypeHeadline = subtypeHeadline,
            BorderlineInsight = borderlineInsight,
            RecommendedCareers = profile.RecommendedCareers.ToList(),
            IdealPartnerTypes = profile.IdealPartners.ToList(),
            Chapters =
            [
                new ReportChapterContent
                {
                    Key = "subtype_at",
                    Title = $"一、深度亚型与临界维度：{fullCode} 的真实底色",
                    Summary = subtypeHeadline,
                    Paragraphs = [.. atParagraphs, borderlineInsight],
                    ActionTips =
                    [
                        isAssertive
                            ? "在给出直接判断前，先停顿 3 秒确认对方的情绪需求。"
                            : "每天设定一个「停止复盘截止时间」（如晚上 22:30 后不再复盘白天得失）。",
                        "当你感到莫名烦躁时，对照你的主要优势与盲点，识别是否是环境剥夺了你的核心能量来源。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "jungian_stack",
                    Title = $"二、荣格八维认知功能栈：{string.Join(" → ", scores.FunctionStack)}",
                    Summary = $"你的大脑最习惯用 {domMeta.Name}({domMeta.Code}) 接收世界，并用 {auxMeta.Name}({auxMeta.Code}) 做出判断或落地。",
                    Paragraphs = jungianParagraphs,
                    ActionTips =
                    [
                        $"激活劣势功能 {infMeta.Code}：{infMeta.GrowthTip}",
                        $"保护盲点功能 {blindMeta.Code}：在涉及「{blindMeta.ShortTitle}」的高风险决策时，主动找擅长该功能的伙伴帮你把关。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "career_wealth",
                    Title = "三、天赋优势、盲点避坑与高潜职业赛道",
                    Summary = $"核心优势：{string.Join("；", profile.Strengths)}",
                    Paragraphs =
                    [
                        $"在职场生态中，{profile.TypeCode} 最大的不可替代性在于：{string.Join("，", profile.Strengths)}。当你把精力集中在这三点时，往往能用 20% 的努力撬动 80% 的产出。",
                        $"需要重点规避的消耗源：{string.Join("；", profile.BlindSpots)}。",
                        $"职业发展建议：{profile.CareerAdvice}"
                    ],
                    ActionTips =
                    [
                        $"优先匹配岗位：{string.Join("、", profile.RecommendedCareers)}。",
                        "面试或挑选团队时，重点考察直属领导的沟通风格与团队自由度是否与你的认知栈匹配。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "intimacy_growth",
                    Title = "四、亲密关系模式与 30 天成长处方",
                    Summary = $"高共鸣搭档参考：{string.Join(" / ", profile.IdealPartners)}",
                    Paragraphs =
                    [
                        profile.LoveAdvice,
                        $"在长期亲密关系中，{fullCode} 最容易陷入的模式是「用自己习惯被爱的方式去爱对方」。当你们发生分歧时，先识别对方是在表达情绪，还是在寻求解决方案。"
                    ],
                    ActionTips =
                    [
                        "邀请你的伴侣或挚友使用你的专属短码进行「双人合盘」，直接生成你们的冲突翻译器。",
                        "本周刻意练习一件「不完美但已完成」的小事，打破固有惯性。"
                    ]
                }
            ]
        };
    }

    public CompatibilityPreview BuildCompatibilityPreview(
        CompatibilityRecord record,
        TestSession initiator,
        TestSession? partner,
        AssessmentScores initiatorScores,
        AssessmentScores? partnerScores,
        int unlockPriceCents)
    {
        var initProfile = MbtiCatalog.GetProfile(initiator.ResultType);
        var initiatorPart = new CompatibilityParticipant
        {
            ShareCode = initiator.ShareCode,
            Nickname = string.IsNullOrWhiteSpace(initiator.Nickname) ? "发起人" : initiator.Nickname!,
            FullTypeCode = $"{initProfile.TypeCode}-{initiator.IdentityVariant}",
            Title = initProfile.Title,
            Group = initProfile.Group
        };

        if (partner is null || partnerScores is null)
        {
            return new CompatibilityPreview
            {
                InviteCode = record.InviteCode,
                IsCompleted = false,
                IsUnlocked = false,
                UnlockPriceCents = unlockPriceCents,
                CreatedAt = record.CreatedAt,
                Initiator = initiatorPart,
                OverallScore = 0,
                RelationArchetype = "等待好友入座",
                FreeSummary = "已生成专属双人合盘通道，邀请好友完成测试或直接输入好友测评短码即可秒出契合度报告。",
                FreeSparkPoints = [],
                LockedChapters = []
            };
        }

        var partProfile = MbtiCatalog.GetProfile(partner.ResultType);
        var partnerPart = new CompatibilityParticipant
        {
            ShareCode = partner.ShareCode,
            Nickname = string.IsNullOrWhiteSpace(partner.Nickname) ? "神秘搭档" : partner.Nickname!,
            FullTypeCode = $"{partProfile.TypeCode}-{partner.IdentityVariant}",
            Title = partProfile.Title,
            Group = partProfile.Group
        };

        var analysis = CompatibilityEngine.Analyze(initiator, partner, initiatorScores, partnerScores);

        return new CompatibilityPreview
        {
            InviteCode = record.InviteCode,
            IsCompleted = true,
            IsUnlocked = false,
            UnlockPriceCents = unlockPriceCents,
            CreatedAt = record.CreatedAt,
            CompletedAt = record.CompletedAt,
            Initiator = initiatorPart,
            Partner = partnerPart,
            OverallScore = analysis.Score,
            RelationArchetype = analysis.Archetype,
            FreeSummary = analysis.FreeSummary,
            FreeSparkPoints = analysis.SparkPoints,
            LockedChapters =
            [
                new ReportChapterPreview
                {
                    Key = "comm_translator",
                    Title = "双人沟通翻译器：听懂对方没说出口的潜台词",
                    EstimatedWords = 540,
                    Teaser = $"当 {initProfile.TypeCode} 遇上 {partProfile.TypeCode}，同一句话在你们各自的认知频道里会被翻译成完全不同的意思..."
                },
                new ReportChapterPreview
                {
                    Key = "conflict_cooldown",
                    Title = "高频吵架雷区预警与 3 句急救降温话术",
                    EstimatedWords = 620,
                    Teaser = $"你们最容易在「{analysis.MainFrictionAxis}」上爆发拉锯战，一旦踩中这个开关..."
                },
                new ReportChapterPreview
                {
                    Key = "collab_blueprint",
                    Title = "恋爱 / 友情 / 职场黄金分工指南",
                    EstimatedWords = 480,
                    Teaser = "如何把你们的性格差异从互相内耗变成顶级互补？这里有一套可直接照做的相处分工表..."
                }
            ],
            FullReport = null
        };
    }

    public CompatibilityFull BuildCompatibilityFull(
        CompatibilityRecord record,
        TestSession initiator,
        TestSession partner,
        AssessmentScores initiatorScores,
        AssessmentScores partnerScores)
    {
        var analysis = CompatibilityEngine.Analyze(initiator, partner, initiatorScores, partnerScores);
        var initName = string.IsNullOrWhiteSpace(initiator.Nickname) ? initiator.ResultType : initiator.Nickname!;
        var partName = string.IsNullOrWhiteSpace(partner.Nickname) ? partner.ResultType : partner.Nickname!;

        return new CompatibilityFull
        {
            DynamicOverview = analysis.DynamicOverview,
            ConflictTriggers = analysis.ConflictTriggers,
            CoolDownScripts = analysis.CoolDownScripts,
            Chapters =
            [
                new ReportChapterContent
                {
                    Key = "comm_translator",
                    Title = "一、双人沟通翻译器：从鸡同鸭讲到秒懂彼此",
                    Summary = $"{initName}({initiator.ResultType}) × {partName}({partner.ResultType}) 专属对话解码",
                    Paragraphs = analysis.CommunicationParagraphs,
                    ActionTips =
                    [
                        "重大沟通前先对齐一句话：「我们现在是在讨论解决方案，还是先各自倾诉感受？」",
                        "把「你为什么总是这样」换成「我刚才听到这句话时的第一反应是...」。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "conflict_cooldown",
                    Title = $"二、高频摩擦点（{analysis.MainFrictionAxis}）与急救降温话术",
                    Summary = "提前排雷 80% 的无效冷战与情绪升级",
                    Paragraphs = analysis.ConflictParagraphs,
                    ActionTips = analysis.CoolDownScripts
                },
                new ReportChapterContent
                {
                    Key = "collab_blueprint",
                    Title = "三、恋爱、挚友与职场搭档黄金分工",
                    Summary = $"关系原型：{analysis.Archetype}（综合契合度 {analysis.Score} 分）",
                    Paragraphs = analysis.CollaborationParagraphs,
                    ActionTips =
                    [
                        $"日常节奏分工：{analysis.RhythmTip}",
                        "每周保留一次互不打扰的「各自充电时间」，关系反而会更黏。"
                    ]
                }
            ]
        };
    }

    private static string BuildBorderlineInsight(AssessmentScores scores, TypeArchetypeData profile)
    {
        if (scores.BorderlineDimensions.Count == 0)
        {
            return $"你的四维倾向分化非常清晰，是典型的原生 {profile.TypeCode} 画像，日常行为与核心原型高度一致。";
        }

        var dimNames = scores.BorderlineDimensions.Select(d => d switch
        {
            "EI" => "外倾/内倾 (E/I 处于 44%–56% 临界区，具备「社交变色龙」双面切换能力)",
            "SN" => "实感/直觉 (S/N 处于临界区，既能仰望星空也能脚踏实地校对细节)",
            "TF" => "理性/共情 (T/F 处于临界区，拥有难得的「情理双修」平衡视野)",
            "JP" => "果断/随性 (J/P 处于临界区，在计划可控与随机应变间切换自如)",
            _ => d
        });

        return $"【临界摇摆维度加权解读】你的 {string.Join("；", dimNames)}。这也是为什么你有时会觉得「我好像既像 {profile.TypeCode} 又像相邻类型」——这并非测不准，而是你拥有更高的环境适应弹性。";
    }
}
