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

        return (resultType, identityVariant, scores);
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
