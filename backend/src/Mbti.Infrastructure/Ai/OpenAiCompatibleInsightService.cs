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
        var dimText = string.Join("，", scores.Dimensions.Select(d => $"{d.Key}:{d.LeftCode}{d.LeftPercent}%/{d.RightCode}{d.RightPercent}%"));
        var stackText = scores.FunctionStack.Count > 0 ? string.Join(" -> ", scores.FunctionStack) : "-";
        var borderlineText = scores.BorderlineDimensions.Count > 0 ? string.Join("、", scores.BorderlineDimensions) : "无明显摇摆";
        var topJungian = string.Join("、", scores.JungianFunctions.Take(4).Select(f => $"{f.Code}({f.Score})"));
        var atypical = string.IsNullOrWhiteSpace(scores.AtypicalFunction) ? "无" : scores.AtypicalFunction;
        var nick = string.IsNullOrWhiteSpace(session.Nickname) ? "朋友" : session.Nickname;

        return $"""
            称呼：{nick}
            人格型：{session.ResultType}-{session.IdentityVariant}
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
