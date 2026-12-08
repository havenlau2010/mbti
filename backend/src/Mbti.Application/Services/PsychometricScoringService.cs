using Mbti.Domain.Entities;
using Mbti.Domain.Models;

namespace Mbti.Application.Services;

public class PsychometricScoringService
{
    private static readonly (string Key, string LeftCode, string RightCode, string LeftLabel, string RightLabel)[] DimensionSpecs =
    [
        ("EI", "E", "I", "外倾 E", "内倾 I"),
        ("SN", "S", "N", "实感 S", "直觉 N"),
        ("TF", "T", "F", "理性 T", "共情 F"),
        ("JP", "J", "P", "果断 J", "随性 P"),
        ("AT", "A", "T", "自信 A", "敏感 T")
    ];

    private static readonly string[] EightFunctions = ["Ni", "Ne", "Si", "Se", "Ti", "Te", "Fi", "Fe"];

    public (string ResultType, string IdentityVariant, AssessmentScores Scores) Score(
        Questionnaire questionnaire,
        IReadOnlyCollection<QuestionAnswerItem> answers)
    {
        var answerMap = answers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => Math.Clamp(g.Last().Value, 1, 5));

        var dimSums = DimensionSpecs.ToDictionary(d => d.Key, _ => 0.0);
        var dimMax = DimensionSpecs.ToDictionary(d => d.Key, _ => 0.0);

        var funcSums = EightFunctions.ToDictionary(f => f, _ => 0.0);
        var funcMax = EightFunctions.ToDictionary(f => f, _ => 0.0);

        foreach (var question in questionnaire.Questions)
        {
            var rawVal = answerMap.TryGetValue(question.Id, out var v) ? v : 3;
            var centered = rawVal - 3.0; // -2 .. +2
            var weight = question.Weight <= 0 ? 1.0 : question.Weight;

            if (dimSums.ContainsKey(question.Dimension))
            {
                dimSums[question.Dimension] += centered * question.Direction * weight;
                dimMax[question.Dimension] += 2.0 * weight;
            }
            else if (funcSums.ContainsKey(question.Dimension))
            {
                // 对于八维单极题（1..5 分映射为 0..4）
                var normalized = question.Direction >= 0 ? (rawVal - 1.0) : (5.0 - rawVal);
                funcSums[question.Dimension] += normalized * weight;
                funcMax[question.Dimension] += 4.0 * weight;
            }
        }

        var dimensionResults = new List<DimensionPercentage>(5);
        var borderlineList = new List<string>();

        foreach (var spec in DimensionSpecs)
        {
            var max = dimMax[spec.Key];
            var ratio = max > 0 ? dimSums[spec.Key] / max : 0.0; // -1 .. +1
            var leftPercent = (int)Math.Round(Math.Clamp(50.0 + ratio * 50.0, 5.0, 95.0));
            // 避免 50/50 平局无法决定字母：微调为 51/49
            if (leftPercent == 50)
            {
                leftPercent = dimSums[spec.Key] >= 0 ? 51 : 49;
            }

            var rightPercent = 100 - leftPercent;
            var dominant = leftPercent >= 50 ? spec.LeftCode : spec.RightCode;
            var isBorderline = Math.Abs(leftPercent - 50) <= 6; // 44%..56%

            if (isBorderline && spec.Key != "AT")
            {
                borderlineList.Add(spec.Key);
            }

            dimensionResults.Add(new DimensionPercentage
            {
                Key = spec.Key,
                LeftCode = spec.LeftCode,
                RightCode = spec.RightCode,
                LeftLabel = spec.LeftLabel,
                RightLabel = spec.RightLabel,
                LeftPercent = leftPercent,
                RightPercent = rightPercent,
                DominantCode = dominant,
                IsBorderline = isBorderline
            });
        }

        var resultType = string.Concat(
            dimensionResults[0].DominantCode,
            dimensionResults[1].DominantCode,
            dimensionResults[2].DominantCode,
            dimensionResults[3].DominantCode);

        var identityVariant = dimensionResults[4].DominantCode; // "A" or "T"
        var profile = MbtiCatalog.GetProfile(resultType);

        var ePct = dimensionResults[0].LeftPercent / 100.0;
        var iPct = 1.0 - ePct;
        var sPct = dimensionResults[1].LeftPercent / 100.0;
        var nPct = 1.0 - sPct;
        var tPct = dimensionResults[2].LeftPercent / 100.0;
        var fPct = 1.0 - tPct;
        var jPct = dimensionResults[3].LeftPercent / 100.0;
        var pPct = 1.0 - jPct;

        // 基于四维先验的荣格八维基线权重
        var priorScores = new Dictionary<string, double>
        {
            ["Ni"] = (iPct * 0.45 + nPct * 0.40 + jPct * 0.15) * 100.0,
            ["Ne"] = (ePct * 0.45 + nPct * 0.40 + pPct * 0.15) * 100.0,
            ["Si"] = (iPct * 0.45 + sPct * 0.40 + jPct * 0.15) * 100.0,
            ["Se"] = (ePct * 0.45 + sPct * 0.40 + pPct * 0.15) * 100.0,
            ["Ti"] = (iPct * 0.40 + tPct * 0.45 + pPct * 0.15) * 100.0,
            ["Te"] = (ePct * 0.40 + tPct * 0.45 + jPct * 0.15) * 100.0,
            ["Fi"] = (iPct * 0.40 + fPct * 0.45 + pPct * 0.15) * 100.0,
            ["Fe"] = (ePct * 0.40 + fPct * 0.45 + jPct * 0.15) * 100.0
        };

        var jungianScores = new List<JungianFunctionScore>(8);
        foreach (var fn in EightFunctions)
        {
            var stackIdx = Array.IndexOf(profile.FunctionStack, fn);
            var stackBonus = stackIdx switch
            {
                0 => 14.0,
                1 => 9.0,
                2 => 3.0,
                3 => -6.0,
                _ => -4.0
            };

            double finalScore;
            if (funcMax[fn] > 0)
            {
                var measured = (funcSums[fn] / funcMax[fn]) * 100.0;
                finalScore = measured * 0.72 + (priorScores[fn] + stackBonus) * 0.28;
            }
            else
            {
                finalScore = priorScores[fn] + stackBonus;
            }

            var clamped = (int)Math.Round(Math.Clamp(finalScore, 15.0, 98.0));
            var role = stackIdx switch
            {
                0 => "主导功能",
                1 => "辅助功能",
                2 => "第三功能",
                3 => "劣势功能",
                _ => fn == GetBlindSpotCode(profile.FunctionStack) ? "盲点功能" : "阴影功能"
            };

            jungianScores.Add(new JungianFunctionScore
            {
                Code = fn,
                Name = MbtiCatalog.Functions[fn].Name,
                Role = role,
                Score = clamped
            });
        }

        // 检测非典型高分阴影功能（阴影位中分值 >= 72 且排名前列）
        var atypical = jungianScores
            .Where(j => !profile.FunctionStack.Contains(j.Code) && j.Score >= 70)
            .OrderByDescending(j => j.Score)
            .Select(j => j.Code)
            .FirstOrDefault();

        var scores = new AssessmentScores
        {
            Dimensions = dimensionResults,
            BorderlineDimensions = borderlineList,
            JungianFunctions = jungianScores.OrderByDescending(j => j.Score).ToList(),
            FunctionStack = profile.FunctionStack.ToList(),
            AtypicalFunction = atypical
        };

        scores.Tier = EvaluateTier(resultType, identityVariant, scores, questionnaire.IncludesJungianFunctions);

        return (resultType, identityVariant, scores);
    }

    public static PersonalityTierEvaluation EvaluateTier(
        string resultType,
        string identityVariant,
        AssessmentScores scores,
        bool hasMeasuredFunctions = true)
    {
        var profile = MbtiCatalog.GetProfile(resultType);
        var tierMeta = MbtiTierCatalog.Get(profile.TypeCode);
        var stack = scores.FunctionStack.Count >= 4 ? scores.FunctionStack : profile.FunctionStack.ToList();

        var fnMap = scores.JungianFunctions
            .GroupBy(f => f.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Score, StringComparer.OrdinalIgnoreCase);

        int domScore = fnMap.TryGetValue(stack[0], out var ds) ? ds : 76;
        int auxScore = fnMap.TryGetValue(stack[1], out var aus) ? aus : 66;
        int terScore = fnMap.TryGetValue(stack[2], out var ts) ? ts : 54;
        int infScore = fnMap.TryGetValue(stack[3], out var ins) ? ins : 40;

        var atDim = scores.Dimensions.FirstOrDefault(d => string.Equals(d.Key, "AT", StringComparison.OrdinalIgnoreCase));
        int assertivePct = atDim?.LeftPercent ?? (string.Equals(identityVariant, "A", StringComparison.OrdinalIgnoreCase) ? 66 : 38);

        var coreFourDims = scores.Dimensions
            .Where(d => !string.Equals(d.Key, "AT", StringComparison.OrdinalIgnoreCase))
            .Take(4)
            .ToList();
        double avgExtremity = coreFourDims.Count > 0
            ? coreFourDims.Average(d => Math.Abs(d.LeftPercent - 50))
            : 18.0;

        bool useMeasuredJungian = hasMeasuredFunctions && scores.JungianFunctions.Count >= 4;
        double coreSynergy = Math.Clamp(domScore * 0.42 + auxScore * 0.58, 25.0, 96.0);
        int computedAuxStrength = Math.Clamp(auxScore, 20, 96);
        int computedInferiorBalance;
        bool hasLoopRisk;
        double rawIndex;

        if (useMeasuredJungian)
        {
            hasLoopRisk = terScore >= auxScore + 4 || (assertivePct <= 35 && terScore >= auxScore);
            double loopAdj = terScore > auxScore
                ? -Math.Min(14.0, (terScore - auxScore) * 0.65)
                : Math.Min(6.0, (auxScore - terScore) * 0.25);

            double infHealth = Math.Clamp(
                infScore * 0.72 + Math.Clamp(100.0 - Math.Max(0, domScore - infScore), 15.0, 95.0) * 0.28,
                18.0,
                95.0);
            computedInferiorBalance = (int)Math.Round(infHealth);

            double atypicalBonus = !string.IsNullOrWhiteSpace(scores.AtypicalFunction) && domScore >= 64 ? 4.5 : 0.0;
            double undecidedPenalty = (scores.BorderlineDimensions.Count >= 3 && domScore < 60) ? 7.5 : 0.0;

            rawIndex = coreSynergy * 0.36 + infHealth * 0.34 + assertivePct * 0.30 + loopAdj + atypicalBonus - undecidedPenalty;
        }
        else
        {
            double rigidityPenalty = avgExtremity > 34.0 ? (avgExtremity - 34.0) * 0.9 : 0.0;
            double undecidedPenalty = avgExtremity < 8.0 ? (8.0 - avgExtremity) * 1.1 : 0.0;
            double elasticityBonus = (avgExtremity >= 12.0 && avgExtremity <= 30.0) ? 5.0 : 0.0;

            double estInf = Math.Clamp(100.0 - avgExtremity * 1.35, 28.0, 78.0) * 0.6 + assertivePct * 0.4;
            computedInferiorBalance = (int)Math.Round(Math.Clamp(estInf, 20.0, 92.0));
            hasLoopRisk = assertivePct <= 36 && avgExtremity >= 28.0;

            rawIndex = coreSynergy * 0.32 + estInf * 0.28 + assertivePct * 0.40 + elasticityBonus - rigidityPenalty - undecidedPenalty;
        }

        int integrationIndex = (int)Math.Round(Math.Clamp(rawIndex, 35.0, 96.0));

        string tierCode;
        string tierBadge;
        string tierSubtitle;
        string currentPortrait;
        string nextStageHint;

        if (integrationIndex >= 75)
        {
            tierCode = "Integrated";
            tierBadge = "三阶 · 高阶圆融";
            tierSubtitle = "主副贯通 · 刚柔并济的高阶觉醒态";
            currentPortrait =
                $"你的高阶整合指数达到 {integrationIndex}/100。你不仅稳定发挥了 {profile.TypeCode} 的主导天赋（{stack[0]}）与辅助校准力（{stack[1]}），更难得地对劣势盲区（{stack[3]}）保有觉察与弹性，已展现出「{tierMeta.HighTierTitle.Split('·').Last().Trim()}」的成熟气场。";
            nextStageHint =
                $"如何在极端压力下守住高阶圆融态、彻底免疫「{tierMeta.GripCode}」反扑？启封下方深度长卷查看你的高阶守心处方。";
        }
        else if (integrationIndex >= 55)
        {
            tierCode = "Balanced";
            tierBadge = "二阶 · 持衡期";
            tierSubtitle = "双核协同 · 稳步向高阶跃迁的进阶态";
            currentPortrait =
                $"你的高阶整合指数为 {integrationIndex}/100，处于稳健的「{tierMeta.MidTierTitle.Split('·').Last().Trim()}」阶段。日常状态下你的主副功能（{stack[0]}×{stack[1]}）配合良好，但在连续高压或亲密关系摩擦时，仍可能阶段性滑向「{tierMeta.LoopCode}」防御区。";
            nextStageHint =
                $"你距离高阶圆融态仅差打通劣势功能 {stack[3]} 的关键一环——启封深度长卷获取专属《破除 {tierMeta.LoopCode} 与高阶跃迁处方》。";
        }
        else
        {
            tierCode = "Awakening";
            tierBadge = "一阶 · 破茧期";
            tierSubtitle = "锋芒初显 · 亟待冲破内耗闭环的蓄力态";
            currentPortrait =
                $"你的当前整合指数为 {integrationIndex}/100，正处于破茧蓄力的关键蜕变期。近期外部压力或情绪消耗让你的主导功能（{stack[0]}）单极过载，容易绕开辅助功能 {stack[1]} 而陷入「{tierMeta.LoopCode}」的自我拉扯。这并非缺陷，而是人格升级前的破壁信号。";
            nextStageHint =
                $"如何快速切断「{tierMeta.LoopCode}」内耗开关、迈向从容强大的高阶 {profile.TypeCode}？启封深度长卷获取三步破茧修行处方。";
        }

        return new PersonalityTierEvaluation
        {
            TierCode = tierCode,
            TierBadge = tierBadge,
            TierSubtitle = tierSubtitle,
            IntegrationIndex = integrationIndex,
            AuxiliaryStrength = computedAuxStrength,
            InferiorBalance = computedInferiorBalance,
            EmotionalAnchor = assertivePct,
            HasLoopRisk = hasLoopRisk,
            LoopCode = tierMeta.LoopCode,
            CurrentPortrait = currentPortrait,
            LowTierSnapshot = tierMeta.LowTierSummary,
            HighTierSnapshot = tierMeta.HighTierSummary,
            NextStageHint = nextStageHint
        };
    }

    public static string GetBlindSpotCode(string[] stack)
    {
        // 第7位（PoLR 盲点）即第三功能的态度反转，例如第三为 Fi，盲点为 Fe；第三为 Ti，盲点为 Te
        if (stack.Length < 3) return "Se";
        var tertiary = stack[2];
        return tertiary[1] switch
        {
            _ => FlipAttitude(tertiary)
        };
    }

    private static string FlipAttitude(string fn) =>
        fn[1] == 'i' ? $"{fn[0]}e" : $"{fn[0]}i";
}
