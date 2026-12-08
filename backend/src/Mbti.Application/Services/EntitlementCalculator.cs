namespace Mbti.Application.Services;

public static class EntitlementCalculator
{
    public const int FreeStrategistQuota = 2;
    public const int Pack20Quota = 20;
    public const int Pass30DaysStrategistQuota = 60;
    public const int BundleCoupleVouchers = 2;
    public const int Pass30DaysCoupleVouchers = 3;

    public static int ComputeCoupleVouchersRemaining(int bundlePaidCount, int passPaidCount, int usedVouchers)
        => Math.Max(0, bundlePaidCount * BundleCoupleVouchers + passPaidCount * Pass30DaysCoupleVouchers - usedVouchers);

    public static (int Total, int Used, int Remaining) ComputeStrategistQuota(
        int pack20PaidCount,
        int activePassCount,
        int usedSessionsCount)
    {
        var total = FreeStrategistQuota + pack20PaidCount * Pack20Quota + activePassCount * Pass30DaysStrategistQuota;
        var remaining = Math.Max(0, total - usedSessionsCount);
        return (total, usedSessionsCount, remaining);
    }
}
