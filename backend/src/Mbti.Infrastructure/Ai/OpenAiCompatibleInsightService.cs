using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Mbti.Application.Services;
using Mbti.Domain.Entities;
using Mbti.Domain.Interfaces;
using Mbti.Domain.Models;
using Microsoft.Extensions.Configuration;

namespace Mbti.Infrastructure.Ai;

public class OpenAiCompatibleInsightService(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration) : IAiInsightService
{
    private string BaseUrl => configuration["Ai:BaseUrl"] ?? "https://api.deepseek.com/v1";
    private string ApiKey => configuration["Ai:ApiKey"] ?? string.Empty;
    private string Model => configuration["Ai:Model"] ?? "deepseek-chat";

    public async Task<AiInsightReply> GeneratePersonalLetterAsync(
        TestSession session,
        AssessmentScores scores,
        CancellationToken cancellationToken = default)
    {
        var contextSummary = BuildProfileContext(session, scores);
        var prompt = $"""
            请基于以下用户的 MBTI 与荣格八维测评参数，用温和、犀利且有同理心的中文，写一封约 220–280 字的《致你的一封定制洞察信》：
            {contextSummary}
            要求：
            1. 结合其最显著的维度百分比、临界摇摆维度（如有）和非典型高分功能（如有），点破一个平时最容易被忽略的内耗或反差习惯；
            2. 结尾给出一句具体的今日自我关照建议；
            3. 不要使用 Markdown 标题符号，直接输出自然分段正文。
            """;

        var remote = await TryCallOpenAiAsync(prompt, cancellationToken);
        if (remote is not null)
        {
            return new AiInsightReply(remote, false, Model);
        }

        return new AiInsightReply(BuildFallbackLetter(session, scores), true, "mindprism-rule-coach");
    }

    public async Task<AiInsightReply> AnswerFollowUpAsync(
        TestSession session,
        AssessmentScores scores,
        string question,
        CancellationToken cancellationToken = default)
    {
        var contextSummary = BuildProfileContext(session, scores);
        var prompt = $"""
            你是「心镜 · MindPrism」的人格心理参谋。请结合以下用户的测评画像，针对他的具体问题给出约 200–280 字、可直接落地的中文建议：
            {contextSummary}
            用户提问：{question}
            要求：直接结合其主导功能、盲点功能与 -A/-T 特质给出可操作话术或行动步骤，语气温暖克制、避免空泛鸡汤，不使用 Markdown 标题。
            """;

        var remote = await TryCallOpenAiAsync(prompt, cancellationToken);
        if (remote is not null)
        {
            return new AiInsightReply(remote, false, Model);
        }

        return new AiInsightReply(BuildFallbackAnswer(session, scores, question), true, "mindprism-rule-coach");
    }

    public async Task<AiInsightReply> AnswerCoupleFollowUpAsync(
        CompatibilityRecord record,
        TestSession initiator,
        TestSession partner,
        AssessmentScores initiatorScores,
        AssessmentScores partnerScores,
        string question,
        CancellationToken cancellationToken = default)
    {
        var nameA = string.IsNullOrWhiteSpace(initiator.Nickname) ? initiator.ResultType : $"{initiator.Nickname}({initiator.ResultType}-{initiator.IdentityVariant})";
        var nameB = string.IsNullOrWhiteSpace(partner.Nickname) ? partner.ResultType : $"{partner.Nickname}({partner.ResultType}-{partner.IdentityVariant})";
        var stackA = initiatorScores.FunctionStack.Count >= 2 ? string.Join("->", initiatorScores.FunctionStack.Take(2)) : string.Join("->", MbtiCatalog.GetProfile(initiator.ResultType).FunctionStack.Take(2));
        var stackB = partnerScores.FunctionStack.Count >= 2 ? string.Join("->", partnerScores.FunctionStack.Take(2)) : string.Join("->", MbtiCatalog.GetProfile(partner.ResultType).FunctionStack.Take(2));

        var prompt = $"""
            你是「心镜 · MindPrism」的双人关系心理参谋。请结合以下两人的 MBTI 与荣格八维合盘参数，针对提问给出约 200–280 字、可直接照做的中文沟通建议与 1 句可直接发给对方的破冰话术：
            发起方：{nameA}（主副功能：{stackA}）
            搭档方：{nameB}（主副功能：{stackB}）
            契合指数：{record.OverallScore}% · 关系原型：{record.RelationArchetype}
            用户提问：{question}
            要求：点破双方的认知频道差异，语气温暖中立、不偏袒任何一方，不使用 Markdown 标题。
            """;

        var remote = await TryCallOpenAiAsync(prompt, cancellationToken);
        if (remote is not null)
        {
            return new AiInsightReply(remote, false, Model);
        }

        return new AiInsightReply(
            BuildFallbackCoupleAnswer(initiator, partner, record, question),
            true,
            "mindprism-rule-coach");
    }

    public async Task<StrategistAnalysisResult> AnalyzeChatScenarioAsync(
        string myProfileSummary,
        string opponentSummary,
        string scenario,
        CancellationToken cancellationToken = default)
    {
        var prompt = $$"""
            你是「心镜军师」——精通 MBTI 荣格八维、亲密依恋与高情商微信沟通的实战参谋。
            我方画像：{{myProfileSummary}}
            对方画像：{{opponentSummary}}
            聊天记录 / 冲突场景：{{scenario}}

            请严格只输出一个合法 JSON 对象（不要加 ```json 代码块），包含以下 5 个中文字符串字段：
            {
              "subtext": "60-120字：精准拆解对方这句话背后的真实心理防御、潜台词与情绪需求",
              "gentleReply": "30-80字：可直接复制发送微信的【温柔共情版】回复",
              "boundaryReply": "30-80字：可直接复制发送微信的【清醒边界版】回复（不卑不亢护住底线）",
              "playfulReply": "30-80字：可直接复制发送微信的【松弛拉扯版】回复（带点幽默化解僵局）",
              "actionTip": "30-60字：发完消息后接下来最关键的一个动作提醒"
            }
            """;

        var remote = await TryCallOpenAiAsync(prompt, cancellationToken);
        if (remote is not null)
        {
            var parsed = TryParseStrategistJson(remote, Model);
            if (parsed is not null)
            {
                return parsed;
            }
        }

        return BuildFallbackStrategistResult(myProfileSummary, opponentSummary, scenario);
    }

    private static StrategistAnalysisResult? TryParseStrategistJson(string raw, string model)
    {
        try
        {
            var start = raw.IndexOf('{');
            var end = raw.LastIndexOf('}');
            if (start < 0 || end <= start) return null;
            var json = raw[start..(end + 1)];
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            var subtext = root.TryGetProperty("subtext", out var s) ? s.GetString() : null;
            var gentle = root.TryGetProperty("gentleReply", out var g) ? g.GetString() : null;
            var boundary = root.TryGetProperty("boundaryReply", out var b) ? b.GetString() : null;
            var playful = root.TryGetProperty("playfulReply", out var p) ? p.GetString() : null;
            var tip = root.TryGetProperty("actionTip", out var a) ? a.GetString() : null;

            if (string.IsNullOrWhiteSpace(subtext) ||
                string.IsNullOrWhiteSpace(gentle) ||
                string.IsNullOrWhiteSpace(boundary) ||
                string.IsNullOrWhiteSpace(playful))
            {
                return null;
            }

            return new StrategistAnalysisResult(
                subtext.Trim(),
                gentle.Trim(),
                boundary.Trim(),
                playful.Trim(),
                string.IsNullOrWhiteSpace(tip) ? "发出后先放下手机 15 分钟，把节奏主动权留给自己。" : tip.Trim(),
                false,
                model);
        }
        catch
        {
            return null;
        }
    }

    private static StrategistAnalysisResult BuildFallbackStrategistResult(
        string myProfileSummary,
        string opponentSummary,
        string scenario)
    {
        var s = scenario.Trim();
        var opp = string.IsNullOrWhiteSpace(opponentSummary) ? "对方" : opponentSummary;

        if (s.Contains("加班") || s.Contains("领导") || s.Contains("老板") || s.Contains("同事") || s.Contains("甩锅") || s.Contains("汇报"))
        {
            return new StrategistAnalysisResult(
                $"结合{opp}的处事频道，这段话本质是在「向上或向外转移压力与责任边界」。对方当下更关心结果是否可控、谁能兜底，而不是针对你个人。",
                "收到，我先梳理一下手头现有任务的优先级，预计半小时后把可落地的排期和时间节点发您确认。",
                "明白您的需求。目前我手头正在推进的 A 项目今天必须交付，如果这项需要优先插队，您看 A 项目的节点方便顺延到明早吗？",
                "收到指令！我先把最核心的那 80% 骨架搭出来给您过目，细节部分咱们边跑边校准，保证不掉链子~",
                "发完后同步把关键分工和时间点留一段文字在群里或备忘录，避免口头承诺后续扯皮。",
                true,
                "mindprism-rule-coach");
        }

        if (s.Contains("已读") || s.Contains("没回") || s.Contains("冷") || s.Contains("敷衍") || s.Contains("忙"))
        {
            return new StrategistAnalysisResult(
                $"结合{opp}的心理状态，沉默或回复变短通常出于「高负荷电量耗尽」或「回避潜在情绪追责」。此时若连续追问，极易触发对方的防御退缩开关。",
                "看你今天应该忙坏了，先忙完手头的事早点休息呀，等你电量回满咱们再慢慢聊~",
                "感觉你这两天节奏挺满的，我先去忙自己的事了，等你方便聊的时候再找我就好。",
                "捕捉到一只电量告急选手！给你投喂一个虚拟抱抱，今天先批准你离线充电，明天见~",
                "发送后切忌再发第二条补充消息，去专注做一件自己的事，把空间感还给关系。",
                true,
                "mindprism-rule-coach");
        }

        if (s.Contains("生气") || s.Contains("吵") || s.Contains("委屈") || s.Contains("算了") || s.Contains("随便"))
        {
            return new StrategistAnalysisResult(
                $"当{opp}说出这类带刺或退缩的话时，表层是在推开你，底层潜台词往往是「我此刻感到不被理解，但我不知道怎么体面地要一个台阶」。",
                "我刚刚仔细想了想，刚才语气确实太急了，让你觉得委屈不是我的本意。抱抱你，等你气消一点我带你去吃点喜欢的？",
                "我非常在意你的感受，但也不希望咱们用冷话互相消耗。我们各自冷静 20 分钟，晚点心平气和把这件事说开。",
                "警报解除！本回合我申请主动交出投降小白旗，申请用一杯热奶茶换一个重新对话的机会~",
                "在对方情绪峰值时先接住情绪、暂缓讲道理，等对方语气软下来再复盘具体细节。",
                true,
                "mindprism-rule-coach");
        }

        return new StrategistAnalysisResult(
            $"从{opp}与我方（{myProfileSummary}）的互动结构来看，对方这句话带着试探与自我保护的双重意味——既想确认你的真实态度，又不想让自己显得过于被动。",
            "听你这么说我挺有共鸣的，其实我也很看重咱们之间的默契，今晚方便的话我们可以展开聊聊你的想法。",
            "明白你的意思了。这件事我也有自己的考量和节奏，我希望我们能把各自的期待坦诚对齐后再做决定。",
            "哇，你这个角度还挺戳中我的！先卖个关子，留到咱们下次见面当面揭晓答案怎么样？",
            "回复保持简短留白，观察对方下一句的投入度，再决定是否推进更深的话题。",
            true,
            "mindprism-rule-coach");
    }

    private async Task<string?> TryCallOpenAiAsync(string userPrompt, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            return null;
        }

        try
        {
            var client = httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(20);

            var endpoint = $"{BaseUrl.TrimEnd('/')}/chat/completions";
            var payload = new
            {
                model = Model,
                temperature = 0.7,
                max_tokens = 600,
                messages = new object[]
                {
                    new { role = "system", content = "你是一位精通荣格八维认知心理学与亲密/职场沟通的东方心理咨询师，回答简洁犀利且充满善意。" },
                    new { role = "user", content = userPrompt }
                }
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiKey);
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await client.SendAsync(req, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await resp.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return string.IsNullOrWhiteSpace(content) ? null : content.Trim();
        }
        catch
        {
            return null;
        }
    }

    private static string BuildProfileContext(TestSession session, AssessmentScores scores)
    {
        var tier = scores.Tier ?? PsychometricScoringService.EvaluateTier(
            session.ResultType,
            session.IdentityVariant,
            scores,
            !string.Equals(session.QuestionnaireCode, "quick_28", StringComparison.OrdinalIgnoreCase));
        var dimText = string.Join("，", scores.Dimensions.Select(d => $"{d.Key}:{d.LeftCode}{d.LeftPercent}%/{d.RightCode}{d.RightPercent}%"));
        var stackText = scores.FunctionStack.Count > 0 ? string.Join(" -> ", scores.FunctionStack) : "-";
        var borderlineText = scores.BorderlineDimensions.Count > 0 ? string.Join("、", scores.BorderlineDimensions) : "无明显摇摆";
        var topJungian = string.Join("、", scores.JungianFunctions.Take(4).Select(f => $"{f.Code}({f.Score})"));
        var atypical = string.IsNullOrWhiteSpace(scores.AtypicalFunction) ? "无" : scores.AtypicalFunction;
        var nick = string.IsNullOrWhiteSpace(session.Nickname) ? "朋友" : session.Nickname;

        return $"""
            称呼：{nick}
            人格型：{session.ResultType}-{session.IdentityVariant}
            当前心镜阶位：{tier.TierBadge}（整合指数 {tier.IntegrationIndex}/100，潜在循环：{tier.LoopCode}）
            五维百分比：{dimText}
            临界摇摆维度：{borderlineText}
            理论功能栈：{stackText}
            实测前四高分功能：{topJungian}
            非典型高分阴影功能：{atypical}
            """;
    }

    private static string BuildFallbackLetter(TestSession session, AssessmentScores scores)
    {
        var profile = MbtiCatalog.GetProfile(session.ResultType);
        var nick = string.IsNullOrWhiteSpace(session.Nickname) ? "见信的你" : session.Nickname;
        var fullCode = $"{profile.TypeCode}-{session.IdentityVariant}";
        var dom = scores.FunctionStack.FirstOrDefault() ?? profile.FunctionStack[0];
        var inf = scores.FunctionStack.ElementAtOrDefault(3) ?? profile.FunctionStack[3];
        var isTurbulent = session.IdentityVariant == "T";

        var borderlineClause = scores.BorderlineDimensions.Count > 0
            ? $"你在 {string.Join("、", scores.BorderlineDimensions)} 维度上正处于 44%–56% 的临界摇摆区间，这说明你并不是刻板的标签，而是已经在现实历练中长出了双面弹性。"
            : $"你在这份测评中展现出了非常清晰的四维分化，意味着你对自己的偏好与边界有着极强的本能直觉。";

        var atypicalClause = !string.IsNullOrWhiteSpace(scores.AtypicalFunction)
            ? $"尤其难得的是，你的非典型功能 {scores.AtypicalFunction} 得分颇高，这是你在人群中脱颖而出的隐形复合武器。"
            : $"你的主导引擎 {dom} 平时运转极为顺畅，但当压力持续累积时，要留心第四位的劣势功能 {inf} 突然跳出来制造反常焦虑。";

        var variantNote = isTurbulent
            ? "作为 -T 亚型，你的敏感与高标准成就了你的细腻，却也常常让你在夜深人静时过度复盘。"
            : "作为 -A 亚型，你的果断与自我笃定帮你挡掉了大半外界噪音，但偶尔也可以慢半拍倾听身边人未说出口的脆弱。";

        return $"{nick}，展信安：\n\n" +
               $"当 {fullCode}（{profile.Title}）的画像在你面前展开时，我想提醒你：{borderlineClause}{variantNote}\n\n" +
               $"{atypicalClause} 很多时候，让我们精疲力竭的并不是任务本身，而是「一边强迫自己扮演不擅长的角色，一边又责怪自己做得不够好」。\n\n" +
               $"今日送你一句处方：先接纳 {dom} 带给你的天赋，也允许自己偶尔把没做完的事留到明天，你不必每时每刻都保持满分。";
    }

    private static string BuildFallbackAnswer(TestSession session, AssessmentScores scores, string question)
    {
        var profile = MbtiCatalog.GetProfile(session.ResultType);
        var fullCode = $"{profile.TypeCode}-{session.IdentityVariant}";
        var dom = scores.FunctionStack.FirstOrDefault() ?? profile.FunctionStack[0];
        var aux = scores.FunctionStack.ElementAtOrDefault(1) ?? profile.FunctionStack[1];
        var blind = PsychometricScoringService.GetBlindSpotCode(profile.FunctionStack);
        var q = question.Trim();

        if (q.Contains("高阶") || q.Contains("低阶") || q.Contains("进阶") || q.Contains("循环") || q.Contains("成长"))
        {
            var tier = scores.Tier ?? PsychometricScoringService.EvaluateTier(
                session.ResultType,
                session.IdentityVariant,
                scores,
                !string.Equals(session.QuestionnaireCode, "quick_28", StringComparison.OrdinalIgnoreCase));
            var tierMeta = MbtiTierCatalog.Get(profile.TypeCode);
            return $"关于你从【{tier.TierBadge}（{tier.IntegrationIndex}分）】迈向更高阶 {fullCode} 的实战路径：\n" +
                   $"1. 警惕一三死循环：当你处于高压防御态时，最容易跳过辅助功能 {aux} 而滑入「{tierMeta.LoopCode}」；\n" +
                   $"2. 借辅助功能破局：{tierMeta.EvolutionPrescriptions.FirstOrDefault()}\n" +
                   $"3. 高阶圆融标志：{tierMeta.HighTierSummary}";
        }

        if (q.Contains("领导") || q.Contains("上司") || q.Contains("职场") || q.Contains("同事") || q.Contains("工作"))
        {
            return $"针对你提到的职场困扰，结合 {fullCode} 的认知顺序（主导 {dom} + 辅助 {aux}）：\n" +
                   $"1. 先隔离情绪与事实：不要把对方对方案或细节的挑剔，等价为对你个人能力的否定；\n" +
                   $"2. 借用你的辅助功能 {aux} 说话：沟通时先用「目标—结论—下一步时间点」三段式锚定共识，减少长篇铺垫；\n" +
                   $"3. 规避盲点 {blind}：对于自己最容易疏漏的琐碎流程或人情客套，直接用清单/模板固化下来，把精力留给你最擅长的核心产出。";
        }

        if (q.Contains("恋爱") || q.Contains("伴侣") || q.Contains("对象") || q.Contains("喜欢") || q.Contains("吵架") || q.Contains("关系"))
        {
            return $"在亲密关系场景下，{fullCode} 最容易卡在「用自己的表达惯性去期待对方回应」：\n" +
                   $"1. 暂停脑补：当对方沉默或语气变冷时，先问一句「你现在是想听我帮你想办法，还是想让我抱抱你」；\n" +
                   $"2. 发挥 {dom} 的真诚优势，但把模糊期待说成具体请求（例如把「你都不关心我」换成「今晚希望你能陪我散步 20 分钟」）；\n" +
                   $"3. 如果对方与你人格差异较大，建议直接用你的专属合盘链接生成双人沟通翻译器。";
        }

        if (q.Contains("内耗") || q.Contains("焦虑") || q.Contains("失眠") || q.Contains("复盘") || q.Contains("累"))
        {
            return $"对于 {fullCode} 的情绪内耗，最有效的止损方式不是「强迫自己别想」，而是物理切换认知通道：\n" +
                   $"1. 限制反刍时间：给自己定一个 15 分钟的「复盘闹钟」，写下 3 个客观可控的动作后立刻合上笔记本；\n" +
                   $"2. 给主导功能 {dom} 减负：如果平时用脑/共情过度，去散步、整理桌面或做一顿简单的饭，用温和的感官体验把注意力拉回当下；\n" +
                   $"3. 记住你的核心优势（{string.Join("、", profile.Strengths)}），不必用别人的尺子惩罚自己。";
        }

        return $"结合你的 {fullCode}（{profile.Title}）认知画像来拆解这个问题：\n" +
               $"你最顺手的底层武器是主导功能 {dom} 与辅助功能 {aux}，而盲点集中在 {blind}。处理当前问题时，建议先用 {dom} 看清你真正想要的核心结果，再借由 {aux} 拆出今天就能落地的第一步小动作（控制在 20 分钟内可完成）。\n" +
               $"同时避开「{profile.BlindSpots.FirstOrDefault() ?? "过度追求一次到位"}」的陷阱，先完成、再微调，你会很快找回掌控感。";
    }

    private static string BuildFallbackCoupleAnswer(
        TestSession a,
        TestSession b,
        CompatibilityRecord record,
        string question)
    {
        var typeA = $"{a.ResultType}-{a.IdentityVariant}";
        var typeB = $"{b.ResultType}-{b.IdentityVariant}";
        var nameA = string.IsNullOrWhiteSpace(a.Nickname) ? typeA : $"{a.Nickname}({typeA})";
        var nameB = string.IsNullOrWhiteSpace(b.Nickname) ? typeB : $"{b.Nickname}({typeB})";
        var sameF = a.ResultType.Length >= 3 && b.ResultType.Length >= 3 && a.ResultType[2] == b.ResultType[2];
        var sameJ = a.ResultType.Length >= 4 && b.ResultType.Length >= 4 && a.ResultType[3] == b.ResultType[3];
        var q = question.Trim();

        if (q.Contains("吵架") || q.Contains("冷战") || q.Contains("生气") || q.Contains("矛盾") || q.Contains("破冰"))
        {
            var tfTip = sameF
                ? "你们同频点在于价值判断接近，但容易在情绪高峰期互相憋着等对方先低头。"
                : "T 型方在急着找「谁对谁错/怎么解决」，而 F 型方其实在等一句「我看见你委屈了」。";
            return $"针对 {nameA} 与 {nameB}（「{record.RelationArchetype}」· {record.OverallScore}%）的冲突破冰建议：\n" +
                   $"1. 识别错位：{tfTip}\n" +
                   $"2. 30 分钟降温约定：谁先觉察到语气变硬，就主动喊停，避免用绝对化字眼翻旧账；\n" +
                   $"3. 可直接复制的破冰话术：「刚才我有点着急了，但我更在乎我们俩的感受。等会冷静 20 分钟，我带你去吃点喜欢的，我们好好抱一下再聊这件事？」";
        }

        if (q.Contains("约会") || q.Contains("礼物") || q.Contains("旅行") || q.Contains("规划") || q.Contains("相处"))
        {
            var jpTip = sameJ
                ? "你们对确定性/随性的节奏一致，重点在于提前对齐彼此的体力电量。"
                : "J 型方负责把关键车票/酒店底线定稳，P 型方负责在行程里留出 30% 的惊喜探索空间，彼此都不必互相勉强。";
            return $"结合 {nameA} 与 {nameB} 的日常相处节奏：{jpTip}\n" +
                   $"平时沟通时，一方先用 1 句话说清「今天需要情绪陪伴还是具体建议」，另一方接住后，日常摩擦至少能减少一大半。";
        }

        return $"从 {nameA} × {nameB}（「{record.RelationArchetype}」· 契合度 {record.OverallScore}%）的互动模式来看：\n" +
               $"1. 你们在核心视角上自带互补张力，处理这个问题时，不要试图把对方改造成和自己一样；\n" +
               $"2. 建议先由更擅长共情或表达的一方打开对话窗口，用「我希望我们……」替代「你为什么总是……」，再用具体的 1 件小行动把共识落地。\n" +
               $"可直接发送的一句话：「我们性格频道不太一样，但我想更懂你一点，今晚方便聊聊这件事你的真实想法吗？」";
    }
}
