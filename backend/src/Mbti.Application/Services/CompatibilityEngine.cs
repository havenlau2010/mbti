using Mbti.Domain.Entities;
using Mbti.Domain.Models;

namespace Mbti.Application.Services;

public record CompatibilityAnalysisResult(
    int Score,
    string Archetype,
    string FreeSummary,
    List<string> SparkPoints,
    string MainFrictionAxis,
    string DynamicOverview,
    List<string> ConflictTriggers,
    List<string> CoolDownScripts,
    List<string> CommunicationParagraphs,
    List<string> ConflictParagraphs,
    List<string> CollaborationParagraphs,
    string RhythmTip);

public static class CompatibilityEngine
{
    public static CompatibilityAnalysisResult Analyze(
        TestSession a,
        TestSession b,
        AssessmentScores scoresA,
        AssessmentScores scoresB)
    {
        var tA = a.ResultType.PadRight(4, 'I');
        var tB = b.ResultType.PadRight(4, 'I');

        var sameE = tA[0] == tB[0];
        var sameN = tA[1] == tB[1];
        var sameF = tA[2] == tB[2];
        var sameJ = tA[3] == tB[3];

        // 经典四维关系原型与加分模型
        int score = 70;
        if (sameN) score += 11; // 信息接收频道一致最省沟通成本
        if (!sameE) score += 6; // E/I 互补往往更容易形成交流张力
        if (!sameF) score += 4; // T/F 互补带来视角拓展但也需要翻译
        if (sameJ) score += 3; else score += 1;

        // 对偶/黄金搭档额外加成 (如 INFJ-ENTP, INTJ-ENFP, ISFJ-ESTP 等：N/S 同频且外内倾互补、J/P 互补)
        if (sameN && !sameE && !sameJ) score += 6;
        if (tA == tB) score += 4; // 同型镜像默契度

        // 微调：维度差值过大时略扣分，保持 58..97 合理分布
        var dimDiffSum = 0;
        for (int i = 0; i < 4; i++)
        {
            var leftA = scoresA.Dimensions.ElementAtOrDefault(i)?.LeftPercent ?? 50;
            var leftB = scoresB.Dimensions.ElementAtOrDefault(i)?.LeftPercent ?? 50;
            dimDiffSum += Math.Abs(leftA - leftB);
        }
        score = Math.Clamp(score - (dimDiffSum / 45), 58, 97);

        string archetype = DetermineArchetype(tA, tB, sameE, sameN, sameF, sameJ);
        string frictionAxis = DetermineMainFriction(sameE, sameN, sameF, sameJ);

        var nameA = string.IsNullOrWhiteSpace(a.Nickname) ? tA : $"{a.Nickname}({tA})";
        var nameB = string.IsNullOrWhiteSpace(b.Nickname) ? tB : $"{b.Nickname}({tB})";

        var stackA = scoresA.FunctionStack.Count >= 2 ? scoresA.FunctionStack : MbtiCatalog.GetProfile(tA).FunctionStack.ToList();
        var stackB = scoresB.FunctionStack.Count >= 2 ? scoresB.FunctionStack : MbtiCatalog.GetProfile(tB).FunctionStack.ToList();
        var domA = stackA[0];
        var auxA = stackA[1];
        var domB = stackB[0];
        var auxB = stackB[1];

        var varA = string.IsNullOrWhiteSpace(a.IdentityVariant) ? "A" : a.IdentityVariant;
        var varB = string.IsNullOrWhiteSpace(b.IdentityVariant) ? "A" : b.IdentityVariant;
        var emotionalDynamic = (varA, varB) switch
        {
            ("A", "A") => "【双 -A 稳健同盟】你们情绪底色都很笃定，遇事极少互相指责内耗，但要小心「各自太独立、不愿示弱求助」带来的疏离感。",
            ("T", "T") => "【双 -T 敏感共振】你们拥有极高的共情细腻度，能一眼看穿对方的小情绪；但高压期也容易出现「焦虑相互放大」，需要一方先喊停。",
            _ => "【A × T 互补锚点】一方情绪稳健（-A）能做关系里的压舱石，另一方敏锐细腻（-T）能感知关系温度；但吵架时 -A 切忌把 -T 的敏感当成「小题大做」。"
        };

        var jungianInteraction = domA == domB
            ? $"你们的主导功能同为 {domA}，看待世界的第一反应惊人一致，沟通几乎零门槛；但也容易在共同盲点上同时踩坑。"
            : domA[0] == domB[0]
                ? $"你们的主导功能构成镜像互补（{domA} × {domB}）：在同一个领域一个向内深挖本质、一个向外拓展边界，是极佳的认知镜像。"
                : $"当 {nameA} 动用主导功能 {domA}（辅助 {auxA}）与 {nameB} 的主导功能 {domB}（辅助 {auxB}）协作时，你们分别负责了信息洞察与现实判断的两个不同切面，天然不容易产生盲区。";

        var sparkPoints = new List<string>
        {
            sameN
                ? $"认知频道同频（同为 {tA[1]} 型）：聊起天来经常不用铺垫背景，一个眼神就能接住彼此的脑洞或关注点。"
                : $"视角互补（{tA[1]} × {tB[1]}）：一个擅长看长远大图与隐喻，一个擅长盯现实细节与当下体验，组合起来极少遗漏盲区。",
            sameF
                ? $"决策价值同向（同为 {tA[2]} 型）：你们在判断「什么是对的、什么让人舒服」上天然容易达成一致。"
                : $"情理互补（{tA[2]} × {tB[2]}）：一个提供冷静客观的解法，一个接住柔软细腻的情绪，是绝佳的「头脑+心脏」搭档。",
            sameE
                ? $"社交能量同步（同为 {tA[0]} 型）：对聚会频率与独处需求高度一致，很少因为「去不去社交」闹别扭。"
                : $"能量互补（{tA[0]} × {tB[0]}）：外向方负责破冰带动节奏，内向方负责沉淀深度与把关，相处自带舒适张力。"
        };

        var freeSummary = $"{nameA} 与 {nameB} 属于「{archetype}」（综合契合度 {score}%）。你们之间既有天然的吸引力，也在「{frictionAxis}」上藏着需要磨合的成长密码。";

        var commParagraphs = new List<string>
        {
            sameN
                ? $"你们共享 {tA[1]} 信息处理频道，这是关系中最省力的地方。{nameA} 抛出的梗或担忧，{nameB} 往往能迅速抓到重点。"
                : $"你们最大的沟通翻译成本来自 {tA[1]} 与 {tB[1]} 的差异：S 型倾听时关注「具体发生了什么、怎么做」，而 N 型表达时往往在说「这背后的象征和未来趋势」。聊天时多问一句「你是想聊具体方案，还是在探讨可能性？」，能立刻消除 70% 的误解。",
            sameF
                ? $"同为 {tA[2]} 型让你们在冲突时更容易共情对方的判断基准，但也要小心不要因为太顺着同一套逻辑而忽略另一半视角。"
                : $"当一方（T 型）下意识给出分析建议、另一方（F 型）其实只想得到情绪安抚时，T 型请记住：先用 1 分钟共情，再花 5 分钟解决；F 型请记住：对方直接给方案，往往就是他最笨拙但最真诚的爱。",
            $"【荣格八维认知碰撞】{jungianInteraction}"
        };

        var conflictTriggers = new List<string>
        {
            !sameJ ? "J 型嫌弃 P 型拖延改计划，P 型觉得 J 型控制欲太强、不够松弛。" : "双方都很坚持自己的节奏或标准，一旦观点相左容易陷入硬碰硬。",
            !sameF ? "一方觉得「你太冷血不顾我感受」，另一方觉得「你怎么不讲逻辑只闹情绪」。" : "共情太深时容易一起陷入情绪共振，理性过强时又容易把关系谈成商务合作。",
            !sameE ? "E 型渴望高频分享实时沟通，I 型在高压下需要断联静默充电，容易被误判为冷暴力。" : "同为 I 型容易陷入「各自等对方先开口」的沉默期；同为 E 型则可能抢话叠 Buff。",
            $"{(varA == "T" && varB == "T" ? "双方同为 -T 敏感亚型，疲惫时容易把一句无心之言脑补成负面否定，引发连环情绪防御。" : "一方 -A 习惯快速翻篇，另一方若仍在消化情绪，容易产生「你根本不在乎我感受」的错位。")}"
        };

        var coolDownScripts = new List<string>
        {
            "「我现在大脑过载了，不是不想理你，给我 30 分钟冷静一下，待会我主动来抱你继续聊。」",
            "「我刚才说方案不是否定你的感受，我其实很心疼你今天受的委屈。」",
            "「这件事我们可以按你的直觉来试一次，但底线部分咱们先约定好止损点。」"
        };

        var conflictParagraphs = new List<string>
        {
            $"在所有潜在分歧中，你们最需要警惕的是「{frictionAxis}」。心理学上，大部分亲密关系内耗并不是因为不爱，而是双方都在用「自己最安全的方式」防御不安。",
            emotionalDynamic,
            $"给 {nameA} 的提醒：当你感到不适时，尽量用「我感到……」代替「你总是……」；给 {nameB} 的提醒：看到对方情绪波动时，先稳住身体姿态和语气，安全感比输赢重要得多。"
        };

        var collabParagraphs = new List<string>
        {
            $"在日常相处与协作中，{nameA}({tA}) 更适合承担自己主导功能擅长的角色，而 {nameB}({tB}) 则可以自然补位。",
            "无论是作为情侣、挚友还是工作拍档，最理想的状态不是把对方改造成和自己一样，而是把彼此当作外挂大脑——你看不见的盲区，恰好由他来温柔照亮。"
        };

        var rhythmTip = sameJ
            ? (tA[3] == 'J' ? "你们都喜欢确定性，提前定好周末日程与预算会让双方都极其安心。" : "你们都偏爱随性探索，保留 30% 的留白时间，随时来一场说走就走的体验。")
            : "出行或合作时，由 J 型负责订票、时间表与兜底清单，由 P 型负责挖掘宝藏小店、制造惊喜与灵活救场。";

        return new CompatibilityAnalysisResult(
            score,
            archetype,
            freeSummary,
            sparkPoints,
            frictionAxis,
            $"你们的组合呈现典型的「{archetype}」张力结构：在 { (sameN ? "精神共鸣" : "现实互补") } 上天然加分，而在「{frictionAxis}」上需要有意识地使用沟通翻译器。",
            conflictTriggers,
            coolDownScripts,
            commParagraphs,
            conflictParagraphs,
            collabParagraphs,
            rhythmTip
        );
    }

    private static string DetermineArchetype(string tA, string tB, bool sameE, bool sameN, bool sameF, bool sameJ)
    {
        if (tA == tB) return "同频镜像灵魂";
        if (sameN && !sameE && !sameJ) return "黄金互补搭档";
        if (sameN && sameF && !sameE) return "高维精神共振";
        if (sameN && !sameF) return "智识与温度协奏";
        if (!sameN && sameF) return "烟火气与诗意碰撞";
        if (!sameN && sameJ) return "稳健现实同盟";
        return "奇妙反差引力场";
    }

    private static string DetermineMainFriction(bool sameE, bool sameN, bool sameF, bool sameJ)
    {
        if (!sameF) return "T/F 情理表达错位";
        if (!sameJ) return "J/P 秩序与随性节奏差";
        if (!sameN) return "S/N 细节与抽象理解差";
        if (!sameE) return "E/I 社交充电频率差";
        return "相似性格的暗面共振";
    }
}
