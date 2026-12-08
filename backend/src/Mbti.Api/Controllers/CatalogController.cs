using Mbti.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Mbti.Api.Controllers;

[ApiController]
[Route("api/catalog")]
public class CatalogController : ControllerBase
{
    private static readonly string[] GroupOrder = ["NT", "NF", "SJ", "SP"];

    [HttpGet("types")]
    public ActionResult<IEnumerable<object>> GetAllTypes()
    {
        var list = MbtiCatalog.Types.Values
            .OrderBy(t => Array.IndexOf(GroupOrder, t.Group))
            .ThenBy(t => t.TypeCode)
            .Select(t =>
            {
                var tier = MbtiTierCatalog.Get(t.TypeCode);
                return new
                {
                    typeCode = t.TypeCode,
                    title = t.Title,
                    group = t.Group,
                    groupName = t.GroupName,
                    rarity = t.Rarity,
                    motto = t.Motto,
                    primaryColor = t.PrimaryColor,
                    avatarUrl = $"/avatars/{t.TypeCode.ToLowerInvariant()}.svg",
                    keywords = t.Keywords,
                    celebrityMatches = t.CelebrityMatches,
                    functionStack = t.FunctionStack,
                    lowTierTitle = tier.LowTierTitle,
                    highTierTitle = tier.HighTierTitle
                };
            });

        return Ok(list);
    }

    [HttpGet("types/{typeCode}")]
    public ActionResult<object> GetTypeDetail(string typeCode)
    {
        var key = typeCode.Trim().ToUpperInvariant();
        if (!MbtiCatalog.Types.TryGetValue(key, out var t))
        {
            return NotFound(new { message = $"未找到人格类型 {key}" });
        }

        var functionStackDetails = t.FunctionStack.Select((code, index) =>
        {
            var meta = MbtiCatalog.Functions[code];
            var role = index switch
            {
                0 => "主导功能",
                1 => "辅助功能",
                2 => "第三功能",
                _ => "劣势功能"
            };
            return new
            {
                code = meta.Code,
                name = meta.Name,
                role,
                shortTitle = meta.ShortTitle,
                coreDrive = meta.CoreDrive
            };
        });

        var tier = MbtiTierCatalog.Get(t.TypeCode);

        return Ok(new
        {
            typeCode = t.TypeCode,
            title = t.Title,
            group = t.Group,
            groupName = t.GroupName,
            rarity = t.Rarity,
            motto = t.Motto,
            overview = t.Overview,
            primaryColor = t.PrimaryColor,
            avatarUrl = $"/avatars/{t.TypeCode.ToLowerInvariant()}.svg",
            keywords = t.Keywords,
            celebrityMatches = t.CelebrityMatches,
            freeHighlights = t.FreeHighlights,
            strengths = t.Strengths,
            blindSpots = t.BlindSpots,
            recommendedCareers = t.RecommendedCareers,
            idealPartners = t.IdealPartners,
            careerAdvice = t.CareerAdvice,
            loveAdvice = t.LoveAdvice,
            functionStack = t.FunctionStack,
            functionStackDetails,
            tierComparison = new
            {
                loopCode = tier.LoopCode,
                gripCode = tier.GripCode,
                lowTierTitle = tier.LowTierTitle,
                lowTierSummary = tier.LowTierSummary,
                lowTierSignals = tier.LowTierSignals,
                midTierTitle = tier.MidTierTitle,
                midTierSummary = tier.MidTierSummary,
                highTierTitle = tier.HighTierTitle,
                highTierSummary = tier.HighTierSummary,
                highTierSignals = tier.HighTierSignals
            }
        });
    }

    private static readonly string[] OrderedFunctionCodes = ["Ni", "Ne", "Ti", "Te", "Fi", "Fe", "Si", "Se"];

    [HttpGet("functions")]
    public ActionResult<IEnumerable<object>> GetAllFunctions()
    {
        var allTypes = MbtiCatalog.Types.Values.ToList();

        var result = OrderedFunctionCodes.Select(code =>
        {
            var meta = MbtiCatalog.Functions[code];
            var category = code[..1];
            var categoryName = category switch
            {
                "N" => "直觉感知 · N",
                "T" => "理性思维 · T",
                "F" => "价值情感 · F",
                "S" => "感官实感 · S",
                _ => category
            };
            var attitudeCode = code[1..];
            var attitude = attitudeCode == "i" ? "内倾 · 向内沉淀" : "外倾 · 向外探索";
            var oppositeCode = code switch
            {
                "Ni" => "Se",
                "Se" => "Ni",
                "Ne" => "Si",
                "Si" => "Ne",
                "Ti" => "Fe",
                "Fe" => "Ti",
                "Te" => "Fi",
                "Fi" => "Te",
                _ => ""
            };

            var dominantTypes = allTypes
                .Where(t => t.FunctionStack.Length > 0 && t.FunctionStack[0] == code)
                .Select(t => new
                {
                    typeCode = t.TypeCode,
                    title = t.Title,
                    group = t.Group,
                    avatarUrl = $"/avatars/{t.TypeCode.ToLowerInvariant()}.svg"
                });

            var auxiliaryTypes = allTypes
                .Where(t => t.FunctionStack.Length > 1 && t.FunctionStack[1] == code)
                .Select(t => new
                {
                    typeCode = t.TypeCode,
                    title = t.Title,
                    group = t.Group,
                    avatarUrl = $"/avatars/{t.TypeCode.ToLowerInvariant()}.svg"
                });

            return new
            {
                code = meta.Code,
                name = meta.Name,
                shortTitle = meta.ShortTitle,
                coreDrive = meta.CoreDrive,
                category,
                categoryName,
                attitudeCode,
                attitude,
                oppositeCode,
                dominantDesc = meta.DominantDesc,
                auxiliaryDesc = meta.AuxiliaryDesc,
                inferiorDesc = meta.InferiorDesc,
                blindSpotDesc = meta.BlindSpotDesc,
                growthTip = meta.GrowthTip,
                dominantTypes,
                auxiliaryTypes
            };
        });

        return Ok(result);
    }
}
