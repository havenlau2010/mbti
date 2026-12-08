using Mbti.Domain.Entities;
using Mbti.Domain.Models;

namespace Mbti.Application.Services;

public record AttachmentQuestionDef(int Id, string Tag, string Dimension, int Direction, string Prompt);

public class LoveLanguageScore
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Percent { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class AttachmentScores
{
    public int AnxietyScore { get; set; }
    public int AvoidanceScore { get; set; }
    public string StyleCode { get; set; } = string.Empty; // Secure, Anxious, Avoidant, Fearful
    public string StyleName { get; set; } = string.Empty;
    public string StyleSubtitle { get; set; } = string.Empty;
    public List<LoveLanguageScore> LoveLanguages { get; set; } = [];
}

public class AttachmentReportPreview
{
    public string ShareCode { get; set; } = string.Empty;
    public string? Nickname { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsUnlocked { get; set; }
    public int UnlockPriceCents { get; set; }
    public int PassPriceCents { get; set; }
    public string? LinkedMbtiCode { get; set; }
    public string? LinkedMbtiShareCode { get; set; }
    public AttachmentScores Scores { get; set; } = new();
    public string FreeSummary { get; set; } = string.Empty;
    public List<string> FreeHighlights { get; set; } = [];
    public List<ReportChapterPreview> LockedChapters { get; set; } = [];
    public AttachmentReportFull? FullReport { get; set; }
}

public class AttachmentReportFull
{
    public string CrossHeadline { get; set; } = string.Empty;
    public List<ReportChapterContent> Chapters { get; set; } = [];
}

public static class AttachmentEngine
{
    private static readonly (string Code, string Name, string Desc)[] LoveLanguageSpecs =
    [
        ("Words", "肯定的言辞", "一句真诚的赞美、偏爱与口头确认，比昂贵礼物更能融化你的防御。"),
        ("QualityTime", "精心时刻", "放下手机、全神贯注的陪伴与深度聊天，是你确认「被放在心上」的核心信号。"),
        ("Touch", "身体接触", "牵手、拥抱、并肩靠在一起的温度，能瞬间安抚你的神经系统。"),
        ("Acts", "服务的行动", "生病时递来的温水、顺手分担的琐事与靠谱的兑现，比甜言蜜语更有安全感。"),
        ("Gifts", "精心的礼物", "不是看价格，而是对方记得你随口提过的小心愿，这份被惦记的仪式感最打动你。")
    ];

    public static readonly IReadOnlyList<AttachmentQuestionDef> Questions =
    [
        // ANX (6)
        new(1, "消息回复", "ANX", 1, "喜欢的人如果超过两小时没回消息，我心里会忍不住反复猜测「是不是说错话了」或「对方是不是冷淡了」。"),
        new(2, "被抛弃感", "ANX", 1, "在亲密关系里，我经常担心对方并没有像我在乎他那样在乎我。"),
        new(3, "情绪安稳", "ANX", -1, "只要关系大体稳定，伴侣偶尔忙于自己的事没联系我，我也几乎不会感到慌张或胡思乱想。"),
        new(4, "确认需求", "ANX", 1, "如果对方今天语气比平时平淡一点，我需要尽快得到他的口头安抚才能安心睡着。"),
        new(5, "自我价值", "ANX", -1, "即使一段亲密关系出现波动，我也深信自己是值得被爱、有魅力的，不会立刻怀疑自己不够好。"),
        new(6, "分离敏感", "ANX", 1, "每次刚结束愉快的约会分别，或对方提出需要一点独处空间时，我心底总会有淡淡的失落和不安。"),

        // AVO (6)
        new(7, "亲密警戒", "AVO", 1, "当一段关系变得过于亲密、对方开始频繁规划未来或深度依赖我时，我反而本能地想往后退一步。"),
        new(8, "独立习惯", "AVO", 1, "遇到棘手的委屈或低谷时，我宁愿自己关起门消化，也不太习惯向伴侣展露脆弱求助。"),
        new(9, "敞开心扉", "AVO", -1, "向亲近的人坦诚表达「我需要你」「我有点难过」对我来说是一件自然且不尴尬的事。"),
        new(10, "空间边界", "AVO", 1, "如果伴侣每天都想黏在一起或事无巨细报备，我会感到强烈的窒息和被控制感。"),
        new(11, "信任依赖", "AVO", -1, "我享受和伴侣彼此依靠的感觉，完全不会觉得「依赖别人」是一种软弱或风险。"),
        new(12, "退缩本能", "AVO", 1, "一旦预感两个人可能要发生激烈情绪冲突，我的第一反应往往是冷处理、沉默或躲开。"),

        // 五种爱语 (12题: Words 3, QualityTime 3, Touch 2, Acts 2, Gifts 2)
        new(13, "言语肯定", "Words", 1, "听到伴侣认真夸奖我的努力、审美或说出「有你真好」，能让我开心一整周。"),
        new(14, "口头偏爱", "Words", 1, "比起默默做事不说出口，我更希望对方能直接用语言表达喜欢与认可。"),
        new(15, "批评刺痛", "Words", 1, "伴侣一句带刺的否定或冷嘲，对我的伤害往往比普通冷战更深、更难忘。"),

        new(16, "专注陪伴", "QualityTime", 1, "对我而言，最高级的浪漫是两个人关掉干扰、散步聊天或一起做一件小事的专注时光。"),
        new(17, "被敷衍感", "QualityTime", 1, "如果面对面约会时对方一直在刷手机回工作，哪怕他给我买了礼物我也会觉得很失落。"),
        new(18, "深度共频", "QualityTime", 1, "我非常看重每天能有一段只属于两个人的「高质量交流时刻」，分享彼此今天的小情绪。"),

        new(19, "肢体温度", "Touch", 1, "心情不好时，一个长长的拥抱或摸摸头比讲一百句道理都管用。"),
        new(20, "自然贴近", "Touch", 1, "并肩走路时牵着手、看电影时靠在一起，会让我瞬间感到极度踏实与被爱。"),

        new(21, "行动兑现", "Acts", 1, "相比甜言蜜语，我更看重对方是否记得帮我分担琐事、顺路买好我需要的东西或兑现承诺。"),
        new(22, "靠谱感", "Acts", 1, "当对方在我忙得焦头烂额时默默把家里或手头事务替我兜底，那一刻我会觉得他无比迷人。"),

        new(23, "心意仪式", "Gifts", 1, "哪怕只是路边看到觉得像我的小摆件或一束花，只要是他专门为我挑的，我都会珍藏很久。"),
        new(24, "纪念日感", "Gifts", 1, "我非常看重重要日子里「被提前准备过」的小惊喜，它代表你在对方心里的优先级。")
    ];

    public static AttachmentScores Score(IReadOnlyCollection<QuestionAnswerItem> answers)
    {
        var map = answers.GroupBy(a => a.QuestionId).ToDictionary(g => g.Key, g => Math.Clamp(g.Last().Value, 1, 5));

        double anxSum = 0, anxMax = 0;
        double avoSum = 0, avoMax = 0;
        var loveSums = LoveLanguageSpecs.ToDictionary(x => x.Code, _ => 0.0);
        var loveMax = LoveLanguageSpecs.ToDictionary(x => x.Code, _ => 0.0);

        foreach (var q in Questions)
        {
            var raw = map.TryGetValue(q.Id, out var v) ? v : 3;
            if (q.Dimension == "ANX")
            {
                var val = q.Direction >= 0 ? (raw - 1.0) : (5.0 - raw);
                anxSum += val;
                anxMax += 4.0;
            }
            else if (q.Dimension == "AVO")
            {
                var val = q.Direction >= 0 ? (raw - 1.0) : (5.0 - raw);
                avoSum += val;
                avoMax += 4.0;
            }
            else if (loveSums.ContainsKey(q.Dimension))
            {
                loveSums[q.Dimension] += (raw - 1.0);
                loveMax[q.Dimension] += 4.0;
            }
        }

        var anxietyScore = (int)Math.Round(Math.Clamp((anxSum / Math.Max(1, anxMax)) * 90.0 + 5.0, 5.0, 95.0));
        var avoidanceScore = (int)Math.Round(Math.Clamp((avoSum / Math.Max(1, avoMax)) * 90.0 + 5.0, 5.0, 95.0));

        var highAnx = anxietyScore >= 52;
        var highAvo = avoidanceScore >= 52;

        var (styleCode, styleName, styleSubtitle) = (highAnx, highAvo) switch
        {
            (false, false) => ("Secure", "安全依恋型", "既敢靠近深爱，也守得住自我边界"),
            (true, false) => ("Anxious", "焦虑痴迷型", "深情雷达全开，渴望高频确认与偏爱"),
            (false, true) => ("Avoidant", "疏离回避型", "独立克制的孤岛，靠近到阈值就想后退"),
            (true, true) => ("Fearful", "恐惧回避型（矛盾型）", "一边极度渴望被爱，一边又本能防备受伤")
        };

        var loveList = LoveLanguageSpecs.Select(spec =>
        {
            var pct = (int)Math.Round(Math.Clamp((loveSums[spec.Code] / Math.Max(1, loveMax[spec.Code])) * 100.0, 10.0, 98.0));
            return new LoveLanguageScore
            {
                Code = spec.Code,
                Name = spec.Name,
                Percent = pct,
                Description = spec.Desc
            };
        }).OrderByDescending(x => x.Percent).ToList();

        return new AttachmentScores
        {
            AnxietyScore = anxietyScore,
            AvoidanceScore = avoidanceScore,
            StyleCode = styleCode,
            StyleName = styleName,
            StyleSubtitle = styleSubtitle,
            LoveLanguages = loveList
        };
    }

    public static AttachmentReportPreview BuildPreview(
        AttachmentSession session,
        AttachmentScores scores,
        TestSession? linkedMbti,
        int unlockPriceCents,
        int passPriceCents)
    {
        var primaryLove = scores.LoveLanguages.FirstOrDefault()?.Name ?? "精心时刻";
        var linkedMbtiCode = linkedMbti is not null ? $"{linkedMbti.ResultType}-{linkedMbti.IdentityVariant}" : null;

        var freeHighlights = new List<string>
        {
            $"你的依恋底色为「{scores.StyleName}」（亲密焦虑度 {scores.AnxietyScore}% · 亲密回避度 {scores.AvoidanceScore}%）。",
            $"你的第一爱的语言是「{primaryLove}」——这是你感受爱意最快、最直接的接收通道。",
            linkedMbtiCode is not null
                ? $"已自动联动你的 {linkedMbtiCode} 人格档案！交叉解析已在深度长卷中准备就绪。"
                : "你尚未在本设备留存 MBTI 档案；完成任意 3 分钟 MBTI 测试后可自动激活「MBTI × 依恋交叉剖析」。"
        };

        return new AttachmentReportPreview
        {
            ShareCode = session.ShareCode,
            Nickname = session.Nickname,
            CreatedAt = session.CreatedAt,
            IsUnlocked = false,
            UnlockPriceCents = unlockPriceCents,
            PassPriceCents = passPriceCents,
            LinkedMbtiCode = linkedMbtiCode,
            LinkedMbtiShareCode = linkedMbti?.ShareCode,
            Scores = scores,
            FreeSummary = $"{scores.StyleName} · 主爱语「{primaryLove}」：{scores.StyleSubtitle}。",
            FreeHighlights = freeHighlights,
            LockedChapters =
            [
                new ReportChapterPreview
                {
                    Key = "attachment_root",
                    Title = $"一、{scores.StyleName} 的情绪触发器与防御闭环",
                    EstimatedWords = 680,
                    Teaser = $"为什么每当关系进入关键节点，你的焦虑度（{scores.AnxietyScore}%）或回避度（{scores.AvoidanceScore}%）就会悄悄接管理性？..."
                },
                new ReportChapterPreview
                {
                    Key = "mbti_cross",
                    Title = linkedMbtiCode is not null
                        ? $"二、{linkedMbtiCode} × {scores.StyleName} 交叉化学反应"
                        : "二、人格底色 × 依恋类型交叉化学反应（支持联动 MBTI）",
                    EstimatedWords = 760,
                    Teaser = linkedMbtiCode is not null
                        ? $"同为 {linkedMbtiCode}，为何有些人在恋爱里洒脱果断，而你却会触发完全不同的依恋反应？..."
                        : "揭示你的外在性格面具与内在亲密需求之间的反差张力..."
                },
                new ReportChapterPreview
                {
                    Key = "love_languages",
                    Title = $"三、爱的五种语言实操清单（主修「{primaryLove}」）",
                    EstimatedWords = 620,
                    Teaser = "如何把你隐晦的渴望翻译成伴侣听得懂、做得到的具体请求？..."
                },
                new ReportChapterPreview
                {
                    Key = "healing_30days",
                    Title = "四、30 天安全感重塑与反内耗处方",
                    EstimatedWords = 580,
                    Teaser = "一套无需委屈自己、也不必反复试探对方的稳定相处动作清单..."
                }
            ],
            FullReport = null
        };
    }

    public static AttachmentReportFull BuildFull(
        AttachmentSession session,
        AttachmentScores scores,
        TestSession? linkedMbti)
    {
        var primaryLove = scores.LoveLanguages.ElementAtOrDefault(0);
        var secondaryLove = scores.LoveLanguages.ElementAtOrDefault(1);
        var linkedCode = linkedMbti is not null ? $"{linkedMbti.ResultType}-{linkedMbti.IdentityVariant}" : null;

        var rootParagraphs = scores.StyleCode switch
        {
            "Secure" => new List<string>
            {
                $"【安全型底色（焦虑 {scores.AnxietyScore}% / 回避 {scores.AvoidanceScore}%）】你在亲密关系中拥有难得的「情绪弹性」。你既能够坦然享受亲密与依赖，又不会因为对方短暂的忙碌而陷入被抛弃的恐慌。",
                "【潜藏卡点提醒】安全型在遇到高焦虑或高回避伴侣时，最容易出现「单向过度兜底」——因为你情绪稳定，久而久之容易习惯性迁就对方的情绪波动。守住自己的底线节奏，同样是健康关系的必修课。"
            },
            "Anxious" => new List<string>
            {
                $"【焦虑痴迷型机制（焦虑 {scores.AnxietyScore}% / 回避 {scores.AvoidanceScore}%）】你的依恋系统像一台极其敏锐的情绪雷达：对方回复速度变慢、语气少了一个表情，都会被你的大脑瞬间翻译成「关系降温警告」。",
                "【追求确定性的自我消耗】当你因为不安而频繁追问、试探或主动示好时，其实是在替自己寻找安全感，但高强度的确认需求有时会反过来把偏回避型的伴侣推得更远。学会把「对方怎么看我」拉回到「我此刻真正需要什么」，是破局的第一步。"
            },
            "Avoidant" => new List<string>
            {
                $"【疏离回避型机制（焦虑 {scores.AnxietyScore}% / 回避 {scores.AvoidanceScore}%）】独立和自我掌控是你最安全的铠甲。你并非不渴望爱，而是潜意识里默认「如果我不那么需要别人，别人就伤害不到我」。",
                "【靠近后的退缩反射】每当关系迅速升温或对方情绪浓烈时，你会本能地开启「挑毛病」或「突然想一个人待着」的降温开关。如果不想总是在错过之后才后知后觉地怀念，试着在想退缩时直接告诉对方：「我需要静一静，但不是不喜欢你了」。"
            },
            _ => new List<string>
            {
                $"【恐惧回避型（矛盾型）机制（焦虑 {scores.AnxietyScore}% / 回避 {scores.AvoidanceScore}%）】你的内心住着两个拉扯的小人：一边比任何人都渴望炽热、绝对偏爱的亲密连接，另一边又在对方真正走近时感到极度惶恐，下意识筑起高墙。",
                "【推拉循环的破局钥匙】这种「既想被看见、又怕暴露真实脆弱后被否定」的推拉感非常消耗心力。请允许关系慢慢推进，不必在一天之内交出全部真心，也不必因为一点小摩擦就全盘撤退。"
            }
        };

        var crossParagraphs = new List<string>();
        string crossHeadline;
        if (linkedMbti is not null && linkedCode is not null)
        {
            var profile = MbtiCatalog.GetProfile(linkedMbti.ResultType);
            var domFn = profile.FunctionStack[0];
            crossHeadline = $"{linkedCode}（{profile.Title}）× {scores.StyleName}";
            crossParagraphs.Add(
                $"【性格面具与亲密内核的化学反应】对外你是 {linkedCode}（主导认知功能 {domFn}），但在亲密关系深处，你同时运行着「{scores.StyleName}」这套情绪脚本。");
            crossParagraphs.Add(
                linkedMbti.ResultType[2] == 'T'
                    ? $"平时理性克制的 T 型面具，在遇到高 {(scores.AnxietyScore >= 52 ? "焦虑" : "回避")} 依恋触发点时，往往会表现为「用讲道理掩盖委屈」或「突然进入冷静态隔离」。其实对方最想听到的，是你卸下逻辑铠甲后的那一句真实感受。"
                    : $"作为高共情的 F 型，你本身就能感知细微情绪；叠加「{scores.StyleName}」底色后，更容易在关系里过度承担对方的情绪责任。把「理解对方」和「替对方情绪买单」拆分开，你会谈得轻松很多。");
            crossParagraphs.Add(
                linkedMbti.IdentityVariant == "T"
                    ? "由于你的 MBTI 亚型同为 -T（敏感进取），深夜复盘惯性与依恋敏感度容易产生叠加效应。睡前 1 小时尽量避免处理严肃的情感争执。"
                    : "你的 -A 自信亚型在日常能帮你稳住不少情绪，但要注意别用表面的「我没事、无所谓」压抑了真实的依恋需求。");
        }
        else
        {
            crossHeadline = $"{scores.StyleName} × 认知偏好深度解析";
            crossParagraphs.Add(
                $"每个人都有两套系统：一套是日常处事的「MBTI 认知功能栈」，另一套是亲密关系里的「{scores.StyleName} 依恋脚本」。很多情侣之所以互相折磨，是因为拿外在的性格标签去硬套内在的情感防御。");
            crossParagraphs.Add(
                "💡 提示：回到首页花 3 分钟完成一次 MBTI 测评后，重新刷新本页，系统将自动把你的四字母与 -A/-T 亚型关联进本章，免费解锁专属交叉解析！");
        }

        var loveParagraphs = new List<string>
        {
            $"【你的核心接收频道：第一爱语「{primaryLove?.Name}」（{primaryLove?.Percent}%）】{primaryLove?.Description}",
            $"【次级辅助频道：「{secondaryLove?.Name}」（{secondaryLove?.Percent}%）】当第一爱语暂时无法满足时，「{secondaryLove?.Name}」是你第二顺位的情绪补给站。",
            $"【高情商索爱公式】不要让伴侣猜你的爱语，直接把需求翻译成可执行动作。例如对偏重「{primaryLove?.Name}」的你来说，直接告诉对方具体怎么做能让你立刻开心，比冷战测试有效 100 倍。"
        };

        var healingParagraphs = new List<string>
        {
            "【第一周：识别触发器】下次在关系里突然感到焦虑、委屈或想逃避时，先在备忘录记下触发的那句话或那个动作，观察 10 分钟再决定要不要回复。",
            "【第二至三周：练习直接表达】用「我有点需要……」代替反话与试探。健康的亲密关系不需要你完美无瑕，而是允许你带着一点小笨拙去靠近。",
            "【第四周：建立关系外锚点】把至少 30% 的注意力留给自己的事业、热爱与独处充电，当你自身足够丰盈，关系里的每一分爱都会变成锦上添花。"
        };

        return new AttachmentReportFull
        {
            CrossHeadline = crossHeadline,
            Chapters =
            [
                new ReportChapterContent
                {
                    Key = "attachment_root",
                    Title = $"一、{scores.StyleName} 的情绪触发器与防御闭环",
                    Summary = scores.StyleSubtitle,
                    Paragraphs = rootParagraphs,
                    ActionTips =
                    [
                        "情绪上头时先约定「暂停 20 分钟」，不发带刺的长微信。",
                        "区分「对方此刻状态不好」与「对方不爱我了」这两件完全不同的事。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "mbti_cross",
                    Title = $"二、{crossHeadline}",
                    Summary = "性格认知渠道 × 亲密防御脚本的深层共振",
                    Paragraphs = crossParagraphs,
                    ActionTips =
                    [
                        "在关系稳态时主动和伴侣聊一次彼此的「压力逃避/焦虑反应」。",
                        "使用「心镜军师」功能时，系统已自动挂载你的双重画像辅助拆解对话。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "love_languages",
                    Title = $"三、爱的五种语言实操清单（主修「{primaryLove?.Name}」）",
                    Summary = $"你的爱语排序：{string.Join(" > ", scores.LoveLanguages.Select(x => x.Name))}",
                    Paragraphs = loveParagraphs,
                    ActionTips =
                    [
                        $"这周找个轻松的时机，直接分享 1 个能让你感到被爱的「{primaryLove?.Name}」小细节给对方。",
                        "同时也观察伴侣平时最常用哪种方式对你表达关心，别因为频道不同而错过他的爱意。"
                    ]
                },
                new ReportChapterContent
                {
                    Key = "healing_30days",
                    Title = "四、30 天安全感重塑与反内耗处方",
                    Summary = "从「被动等爱确认」走向「稳健表达与双向奔赴」",
                    Paragraphs = healingParagraphs,
                    ActionTips =
                    [
                        "每周留出一次完全不看对方消息的「高质量独处自我充电时刻」。",
                        "允许自己偶尔脆弱，也允许对方偶尔笨拙。"
                    ]
                }
            ]
        };
    }
}
