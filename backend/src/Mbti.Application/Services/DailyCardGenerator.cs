namespace Mbti.Application.Services;

public record DailyMindCard(
    string DateLabel,
    string TypeBadge,
    string Headline,
    string Suitable,
    string Avoid,
    string Prescription,
    string Quote);

public static class DailyCardGenerator
{
    private static readonly string[] Quotes =
    [
        "「风动幡动，不如先安顿好自己的心镜。」",
        "「凡事留三分余地，既放过别人，也松弛自己。」",
        "「真正的笃定，是允许世界偶尔不按剧本走。」",
        "「把注意力从别人的眼光，收回自己脚下的三寸路。」",
        "「情绪只是过客，你才是决定今天去向的主人。」",
        "「少一次无意义的自我反刍，多一次微小的真实行动。」",
        "「和而不同是关系的最高雅量，也是最省力的活法。」"
    ];

    public static DailyMindCard Generate(
        string? mbtiType,
        string? variant,
        string? attachmentStyle,
        DateOnly localDate)
    {
        var typeCode = string.IsNullOrWhiteSpace(mbtiType) ? "MIND" : mbtiType.Trim().ToUpperInvariant();
        var fullBadge = string.IsNullOrWhiteSpace(mbtiType)
            ? "心镜探索者"
            : $"{typeCode}-{(string.IsNullOrWhiteSpace(variant) ? "A" : variant.Trim().ToUpperInvariant())}";

        var seed = Math.Abs(HashCode.Combine(typeCode, localDate.Year, localDate.DayOfYear));
        var dateLabel = $"{localDate:yyyy.MM.dd}";

        string headline;
        string suitable;
        string avoid;
        string prescription;

        if (typeCode == "MIND")
        {
            headline = "宜静观内心，择一卷开启今日探索";
            suitable = "完成一次 3 分钟极速观心测试，或约好友合盘破冰";
            avoid = "在疲惫期勉强自己迎合无效社交";
            prescription = "今天给自己留出 15 分钟无屏幕独处，喝一杯温水，听一首舒缓的歌。";
        }
        else
        {
            var profile = MbtiCatalog.GetProfile(typeCode);
            var dom = profile.FunctionStack[0];
            var inf = profile.FunctionStack[3];

            headline = profile.Group switch
            {
                "NT" => $"主引擎 {dom} 宜聚焦破局，勿陷细节内耗",
                "NF" => $"共情力满格之日，宜先护己再渡人",
                "SJ" => $"秩序稳健之日，宜留三分松弛余地",
                _ => $"灵感行动之日，宜先迈步再微调"
            };

            suitable = (seed % 3) switch
            {
                0 => $"调动你的 {dom} 优势，处理一件拖延已久的核心任务",
                1 => "给在意的人发一条具体、真诚的关心消息",
                _ => "清理桌面或手机相册，给大脑腾出留白空间"
            };

            avoid = (variant == "T" || attachmentStyle == "Anxious")
                ? "深夜反复回放白天对话、脑补他人负面评价"
                : $"压抑劣势功能 {inf}，对不顺眼的小事生硬下结论";

            prescription = attachmentStyle switch
            {
                "Anxious" => "今日提示：对方回复慢时先默念「他在忙自己的事，与爱不爱无关」，把专注力拉回手头。",
                "Avoidant" => "今日提示：想退缩或关机时，试着先留一句「我先忙会儿，晚上找你」，不让关心你的人悬心。",
                "Fearful" => "今日提示：不必一次交出全部期待，允许关系今天只向前靠近一小步。",
                _ => $"今日提示：发挥 {profile.Title} 的天赋底色，但记得在晚上 22:30 后停止复盘得失。"
            };
        }

        var quote = Quotes[seed % Quotes.Length];
        return new DailyMindCard(dateLabel, fullBadge, headline, suitable, avoid, prescription, quote);
    }
}
