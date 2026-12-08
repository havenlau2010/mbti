using Mbti.Domain.Entities;
using Mbti.Domain.Interfaces;
using Mbti.Domain.Models;

namespace Mbti.Application.Services;

public class TemplateReportGenerator : IReportGenerator
{
    public PersonalReportPreview BuildPersonalPreview(TestSession session, AssessmentScores scores, int unlockPriceCents)
    {
        var profile = MbtiCatalog.GetProfile(session.ResultType);
        var tierMeta = MbtiTierCatalog.Get(profile.TypeCode);
        var fullCode = $"{profile.TypeCode}-{session.IdentityVariant}";
        var hasMeasuredFunctions = !string.Equals(session.QuestionnaireCode, "quick_28", StringComparison.OrdinalIgnoreCase);
        scores.Tier ??= PsychometricScoringService.EvaluateTier(session.ResultType, session.IdentityVariant, scores, hasMeasuredFunctions);
        var tier = scores.Tier;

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
                    EstimatedWords = 860,
                    Teaser = session.IdentityVariant == "A"
                        ? "同样是这个人格，你的果断（-A）特质让你避开了80%的同类内耗，但也隐藏了一个容易忽视的盲区..."
                        : "同样是这个人格，你的敏感（-T）特质放大了你的共情与追求极致，也解释了你深夜反复复盘的真正原因..."
                },
                new ReportChapterPreview
                {
                    Key = "jungian_stack",
                    Title = $"荣格八维认知栈与黑化预警：{string.Join(" → ", scores.FunctionStack)}",
                    EstimatedWords = 1050,
                    Teaser = scores.AtypicalFunction is not null
                        ? $"你的阴影功能 {scores.AtypicalFunction} 意外高达同龄人前列，这让你呈现出非典型的高阶复合特征..."
                        : $"你的主导功能 {scores.FunctionStack.ElementAtOrDefault(0) ?? profile.FunctionStack[0]} 与劣势功能 {scores.FunctionStack.ElementAtOrDefault(3) ?? profile.FunctionStack[3]} 正在暗中拉扯你的日常决策，甚至诱发高压黑化反应..."
                },
                new ReportChapterPreview
                {
                    Key = "tier_evolution",
                    Title = $"人格阶位跃迁：破除「{tierMeta.LoopCode}」与高阶整合处方",
                    EstimatedWords = 980,
                    Teaser = $"你当前处于【{tier.TierBadge} · {tier.IntegrationIndex}分】。为什么同样是 {profile.TypeCode}，有人困在「{tierMeta.LowTierTitle.Split('·').Last().Trim()}」反复内耗，而高阶者能进化为「{tierMeta.HighTierTitle.Split('·').Last().Trim()}」？"
                },
                new ReportChapterPreview
                {
                    Key = "career_wealth",
                    Title = "天赋变现路径、职场上下级红黑榜与避坑指南",
                    EstimatedWords = 920,
                    Teaser = $"为什么有些「{profile.RecommendedCareers.FirstOrDefault()}」做得风生水起，而有些同类型却每天消耗殆尽？面对 NT/NF/SJ/SP 领导时..."
                },
                new ReportChapterPreview
                {
                    Key = "intimacy_growth",
                    Title = "亲密关系说明书、依恋卡点与 30 天突破处方",
                    EstimatedWords = 820,
                    Teaser = $"你最容易被 {string.Join(" / ", profile.IdealPartners)} 吸引，却也常常在关系推进到第三个月时卡在同一个死结..."
                }
            ],
            FullReport = null
        };
    }

    public PersonalReportFull BuildPersonalFull(TestSession session, AssessmentScores scores)
    {
        var profile = MbtiCatalog.GetProfile(session.ResultType);
        var tierMeta = MbtiTierCatalog.Get(profile.TypeCode);
        var fullCode = $"{profile.TypeCode}-{session.IdentityVariant}";
        var isAssertive = session.IdentityVariant == "A";
        var hasMeasuredFunctions = !string.Equals(session.QuestionnaireCode, "quick_28", StringComparison.OrdinalIgnoreCase);
        scores.Tier ??= PsychometricScoringService.EvaluateTier(session.ResultType, session.IdentityVariant, scores, hasMeasuredFunctions);
        var tier = scores.Tier;

        var subtypeHeadline = isAssertive
            ? $"{fullCode}（果断自信型）：内核稳健的「破局者」"
            : $"{fullCode}（敏感进取型）：追求极致的「精雕者」";

        var atParagraphs = isAssertive
            ? new List<string>
            {
                $"【情绪锚定与抗压底色】作为 {fullCode}，你的情绪稳定性（-A 维度）高于大多数同类。面对外界质疑、突发变动或阶段性挫败时，你很少陷入漫长的自我怀疑，而是倾向于迅速剥离情绪噪音、把注意力拉回「眼下有哪些可控变量」。这种内在秩序感让你在关键时刻极易成为周围人的定海神针。",
                $"【高光状态 vs 隐性盲区】-A 亚型的红利在于心理恢复速度极快，很少因为别人的三言两语打乱节奏；但它的潜在风险是「过度自信带来的共情钝感」与「问题未彻底消化就强行翻篇」。有时你以为一次冲突已经结束，身边偏敏感（-T）的伴侣或同事其实还在反复咀嚼你当时那句略显生硬的结论。",
                $"【能量续航机制】当外界评价与你的内部判断冲突时，你会本能地启动逻辑屏蔽或目标转移。建议每月留出一次不设 KPI 的「纯粹复盘时刻」，主动听取一两位信任之人的真实反馈，防止自信滑向固执。"
            }
            : new List<string>
            {
                $"【情绪雷达与极致敏锐度】作为 {fullCode}，你的敏感进取（-T 维度）赋予了你极高的自我觉察力与细节警觉度。你很难满足于「凑合就行」，总能比别人更早嗅到方案里的漏洞、关系里的微妙温差以及未来的潜在风险。这种高敏雷达往往是你做出高质量作品和深度共情他人的秘密武器。",
                $"【反刍思维与内耗陷阱】需要注意的是，-T 维度在连续熬夜或高压期极易演变为「反刍思维」——深夜躺在床上反复回放白天某句没说好的话，或者因为 5% 的不完美否定掉 95% 的成绩。请记住：完美主义的本质往往不是追求卓越，而是害怕被批评或被否定。",
                $"【心理能量止损法则】当你陷入自我攻击时，试着把脑海里的「我是不是不够好」强行翻译为「这件事客观上哪一个环节可以微调」。将情绪问题降维成具体动作，能为你省下至少一半的精神内耗。"
            };

        var borderlineInsight = BuildBorderlineInsight(scores, profile);

        var domCode = scores.FunctionStack.ElementAtOrDefault(0) ?? "Ni";
        var auxCode = scores.FunctionStack.ElementAtOrDefault(1) ?? "Te";
        var terCode = scores.FunctionStack.ElementAtOrDefault(2) ?? "Fi";
        var infCode = scores.FunctionStack.ElementAtOrDefault(3) ?? "Se";
        var blindCode = PsychometricScoringService.GetBlindSpotCode(profile.FunctionStack);

        var domMeta = MbtiCatalog.Functions[domCode];
        var auxMeta = MbtiCatalog.Functions[auxCode];
        var terMeta = MbtiCatalog.Functions[terCode];
        var infMeta = MbtiCatalog.Functions[infCode];
        var blindMeta = MbtiCatalog.Functions[blindCode];

        var jungianParagraphs = new List<string>
        {
            $"【第一引擎 · 主导功能 {domMeta.Code} {domMeta.Name}】{domMeta.DominantDesc} 这是你无需耗费意志力、呼吸般自然运行的认知通道，也是你最容易在人群中建立不可替代性的核心天赋。",
            $"【第二引擎 · 辅助功能 {auxMeta.Code} {auxMeta.Name}】{auxMeta.AuxiliaryDesc} 当主导功能负责向外或向内吸收信息/确立方向时，辅助功能负责为你校准现实边界，决定你的想法能否真正落地生根。",
            $"【第三功能 · 调节阀 {terMeta.Code} {terMeta.Name}】处于第三位的 {terMeta.Code}（{terMeta.ShortTitle}）通常带有「孩童般的纯粹与好奇」。平时它能为你带来惊喜与调节，但在疲惫逃避主业时，也容易变成你的舒适区躲避工具。",
            $"【第四功能 · 劣势短板与高压黑化（Grip Stress）{infMeta.Code} {infMeta.Name}】{infMeta.InferiorDesc} 在荣格心理动力学中，当一个人长期透支主导功能却得不到正反馈时，人格会瞬间跌入劣势功能的「黑化失控态」（Grip）：表现为一反常态地执着于 {infMeta.ShortTitle} 的极端面，事后又感到深深的疲惫与懊悔。",
            $"【第七功能 · 盲点警示（PoLR）{blindMeta.Code} {blindMeta.Name}】{blindMeta.BlindSpotDesc} 这块区域是你最容易被他人误解、也最难靠自己单打独斗补齐的死角。"
        };

        if (!string.IsNullOrEmpty(scores.AtypicalFunction) &&
            MbtiCatalog.Functions.TryGetValue(scores.AtypicalFunction, out var atypicalMeta))
        {
            jungianParagraphs.Add(
                $"【非典型高分亮眼信号 · {atypicalMeta.Code} {atypicalMeta.Name}】本次测评显示，虽然 {atypicalMeta.Code} 并非 {profile.TypeCode} 的传统前四位功能，但你的实测得分依然突出。这通常意味着你在后天成长或职业训练中刻意打磨出了跨界能力，让你兼具原生优势与「{atypicalMeta.ShortTitle}」的复合竞争力。");
        }

        var workplaceCommGuide = BuildWorkplaceCommGuide(profile.Group);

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
                            ? "在给出直接判断前，先停顿 3 秒确认对方的情绪需求，避免无意中显得过于强势。"
                            : "每天设定一个「停止复盘截止时间」（如晚上 22:30 后不再复盘白天得失），把大脑交还给睡眠。",
                        "当你感到莫名烦躁或抽离时，对照你的主副功能，识别是否是环境长期剥夺了你的核心能量来源。",
                        "建立一份「高光能量清单」：记录最近三次让你感到心流与充沛的事情，未来优先向此类任务倾斜。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "jungian_stack",
                    Title = $"二、荣格八维认知栈与高压黑化预警：{string.Join(" → ", scores.FunctionStack)}",
                    Summary = $"你的大脑最习惯用 {domMeta.Name}({domMeta.Code}) 确立视角，并用 {auxMeta.Name}({auxMeta.Code}) 做出判断或落地。",
                    Paragraphs = jungianParagraphs,
                    ActionTips =
                    [
                        $"激活劣势功能 {infMeta.Code}：{infMeta.GrowthTip}",
                        $"识别黑化前兆：一旦发现自己突然变得极度挑剔、暴躁或沉迷低级感官刺激，立刻暂停重大决策，先休息 12 小时。",
                        $"保护盲点功能 {blindMeta.Code}：在涉及「{blindMeta.ShortTitle}」的高风险决策时，主动找擅长该功能的伙伴帮你把关。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "tier_evolution",
                    Title = $"三、人格阶位跃迁：破除「{tierMeta.LoopCode}」与高阶圆融修行处方",
                    Summary = $"当前心镜阶位：{tier.TierBadge}（整合指数 {tier.IntegrationIndex}/100 · 主副协同 {tier.AuxiliaryStrength} · 劣势整合 {tier.InferiorBalance}）",
                    Paragraphs =
                    [
                        $"【当前阶位动力学诊断】{tier.CurrentPortrait} 从底层认知参数来看，你的辅助功能（{auxMeta.Code}）支撑度为 {tier.AuxiliaryStrength}/100，劣势功能（{infMeta.Code}）平衡度为 {tier.InferiorBalance}/100，情绪稳态锚点为 {tier.EmotionalAnchor}/100。{(tier.HasLoopRisk ? $"值得注意的是，系统检测到你当前存在明显的「{tierMeta.LoopCode}」内耗倾向——即在压力下容易跳过需要耗费心力的辅助功能 {auxMeta.Code}，退回舒适区的第一与第三功能（{domMeta.Code}+{terMeta.Code}）自我闭环。" : $"可喜的是，你的辅助功能 {auxMeta.Code} 发挥了良好的现实校准作用，有效遏制了滑入「{tierMeta.LoopCode}」的风险。")}",
                        $"【低阶暗面与一三循环拆解】{tierMeta.LoopBreakMechanism} 当长期处于这种失衡态而不自知时，{profile.TypeCode} 往往会呈现出低阶防御画像：{string.Join("；", tierMeta.LowTierSignals)}。",
                        $"【高阶圆融跃迁心法】{tierMeta.HighTierMindset} 当你完成这一跃迁，你将活出高阶 {profile.TypeCode} 最迷人的状态：{string.Join("；", tierMeta.HighTierSignals)}。"
                    ],
                    ActionTips = tierMeta.EvolutionPrescriptions.ToList()
                },
                new ReportChapterContent
                {
                    Key = "career_wealth",
                    Title = "四、天赋变现、职场上下级红黑榜与避坑指南",
                    Summary = $"核心不可替代性：{string.Join("；", profile.Strengths)}",
                    Paragraphs =
                    [
                        $"【天赋变现杠杆】在职场与商业生态中，{profile.TypeCode} 最大的护城河在于：{string.Join("，", profile.Strengths)}。当你把 80% 的精力聚焦在这三点上，而不是死磕自己不擅长的琐碎短板时，往往能用 20% 的努力撬动 80% 的产出与不可替代性。",
                        $"【隐形消耗源预警】你最容易被以下三类环境或任务快速掏空：{string.Join("；", profile.BlindSpots)}。如果一份工作每天都在高频触发你的盲点区，再高的薪资也会迅速消耗你的职业生命力。",
                        $"【职业进阶建议】{profile.CareerAdvice}",
                        workplaceCommGuide
                    ],
                    ActionTips =
                    [
                        $"优先匹配赛道：{string.Join("、", profile.RecommendedCareers)}。",
                        "面试或挑选合作团队时，反向考察直属领导的决策节奏与授权边界，比单纯看公司名气更重要。",
                        "每季度整理一次自己的「代表作与可迁移资产」，确保你的核心能力不依附于单一平台。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "intimacy_growth",
                    Title = "五、亲密关系模式、依恋卡点与 30 天突破处方",
                    Summary = $"高共鸣搭档参考：{string.Join(" / ", profile.IdealPartners)}",
                    Paragraphs =
                    [
                        $"【亲密底色与吸引法则】{profile.LoveAdvice}",
                        $"【关系推进第三个月的典型卡点】在长期亲密关系中，{fullCode} 最容易陷入的模式是「用自己习惯被爱的方式去爱对方」。激情期褪去后，当你感到委屈或疲惫时，往往是因为对方没有按你的认知频道接收信号。先识别对方此刻是在寻求情绪安抚，还是在探讨客观方案，能直接化解 70% 的冷战。",
                        $"【30 天内在成长蓝图】真正成熟的 {fullCode}，既能保持原生人格的锐度与温度，又能温柔地接纳他人的不同。第一周练习「观察而不急着下结论」；第二周练习「清晰表达自己的边界与真实需求」；第三到四周刻意尝试一件「不完美但已完成」的小事，打破固有惯性。"
                    ],
                    ActionTips =
                    [
                        "把你的专属永久合盘链接发给伴侣或挚友，直接生成你们的《冲突翻译器与急救降温话术》。",
                        "在关系发生摩擦时，约定使用「我感到……因为我需要……」句式替代「你总是……」。",
                        "允许自己每周有至少 2 小时完全属于自己的无目的放空时间，先安顿好自己，才能更好地爱人。"
                    ]
                }
            ]
        };
    }

    private static string BuildWorkplaceCommGuide(string group) => group switch
    {
        "NT" => "【职场上下级红黑榜】面对 SJ（传统秩序型）领导时，汇报务必先给结论、数据与时间节点，切忌只讲宏观战略而忽略执行细节；面对 NF（理想共情型）伙伴时，提意见前先肯定对方的初心与价值，避免纯理性拆台让团队气氛骤冷；面对 SP（灵活行动型）同事时，用短期里程碑代替长篇理论说教，效率会翻倍。",
        "NF" => "【职场上下级红黑榜】面对 NT（战略理性型）领导时，汇报请多用结构化要点（1-2-3）和客观收益支撑你的直觉洞察，减少情绪化铺垫；面对 SJ（稳健务实型）上司时，主动对齐可量化的交付标准与截止期限；面对 SP 同事时，明确分工边界，避免因为过度共情而替对方兜底所有杂活。",
        "SJ" => "【职场上下级红黑榜】面对 NT（战略创新型）领导时，先理解对方想突破的底层痛点再补充风险预案，不要一上来就用「以前都是这么做的」泼冷水；面对 NF（理想主义型）同事时，给予适度的情绪认可与意义肯定，能极大激发他们的产出；面对 SP 伙伴时，保留一定弹性空间，重点对齐结果而非死盯过程。",
        _ => "【职场上下级红黑榜】面对 SJ（秩序掌控型）领导时，养成关键节点主动同步进度的习惯，能瞬间赢得对方信任并换取更大的行动自由；面对 NT 上司时，展示你在实战中的快速试错与直觉敏锐度；面对 NF 同事时，多一点耐心倾听对方的理念共鸣，你们能碰撞出极佳的创意火花。"
    };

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
