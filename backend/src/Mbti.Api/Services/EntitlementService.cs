using Mbti.Application.Services;
using Mbti.Domain.Enums;
using Mbti.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Mbti.Api.Services;

public record VisitorEntitlementSnapshot(
    bool HasActivePass,
    DateTimeOffset? PassExpiresAt,
    int RemainingCoupleVouchers,
    int StrategistTotal,
    int StrategistUsed,
    int StrategistRemaining,
    string? BoundAccountKey);

public class EntitlementService(MbtiDbContext db)
{
    public async Task<DateTimeOffset?> GetActivePassExpiryAsync(string visitorToken, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-30);
        var passOrders = await db.Orders.AsNoTracking()
            .Where(o => o.VisitorToken == visitorToken &&
                        o.ProductType == ProductType.AllAccessPass30Days &&
                        o.Status == OrderStatus.Paid)
            .Select(o => new { o.PaidAt, o.CreatedAt })
            .ToListAsync(cancellationToken);

        var latestPassPaidAt = passOrders
            .Select(o => o.PaidAt ?? o.CreatedAt)
            .Where(dt => dt >= cutoff)
            .OrderByDescending(dt => dt)
            .Cast<DateTimeOffset?>()
            .FirstOrDefault();

        return latestPassPaidAt?.AddDays(30);
    }

    public async Task<int> CountRemainingCoupleVouchersAsync(string visitorToken, CancellationToken cancellationToken = default)
    {
        var bundleCount = await db.Orders.AsNoTracking().CountAsync(
            o => o.VisitorToken == visitorToken &&
                 o.ProductType == ProductType.PersonalPlusCoupleBundle &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        var passCount = await db.Orders.AsNoTracking().CountAsync(
            o => o.VisitorToken == visitorToken &&
                 o.ProductType == ProductType.AllAccessPass30Days &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        if (bundleCount == 0 && passCount == 0) return 0;

        var usedVouchers = await db.Orders.AsNoTracking().CountAsync(
            o => o.VisitorToken == visitorToken &&
                 o.ProductType == ProductType.CoupleCompatibilityReport &&
                 o.Status == OrderStatus.Paid &&
                 (o.PayChannel == PayChannel.BundleVoucher || o.OrderNo.StartsWith("MPV")),
            cancellationToken);

        return EntitlementCalculator.ComputeCoupleVouchersRemaining(bundleCount, passCount, usedVouchers);
    }

    public async Task<(int Total, int Used, int Remaining)> GetStrategistQuotaAsync(
        string visitorToken,
        CancellationToken cancellationToken = default)
    {
        var cutoff = DateTimeOffset.UtcNow.AddDays(-30);

        var pack20Count = await db.Orders.AsNoTracking().CountAsync(
            o => o.VisitorToken == visitorToken &&
                 o.ProductType == ProductType.AiStrategistPack20 &&
                 o.Status == OrderStatus.Paid,
            cancellationToken);

        var passOrders = await db.Orders.AsNoTracking()
            .Where(o => o.VisitorToken == visitorToken &&
                        o.ProductType == ProductType.AllAccessPass30Days &&
                        o.Status == OrderStatus.Paid)
            .Select(o => new { o.PaidAt, o.CreatedAt })
            .ToListAsync(cancellationToken);

        var activePassCount = passOrders.Count(o => (o.PaidAt ?? o.CreatedAt) >= cutoff);

        var usedCount = await db.StrategistSessions.AsNoTracking()
            .CountAsync(s => s.VisitorToken == visitorToken, cancellationToken);

        return EntitlementCalculator.ComputeStrategistQuota(pack20Count, activePassCount, usedCount);
    }

    public async Task<bool> IsPersonalMbtiUnlockedAsync(
        string shareCode,
        string visitorToken,
        CancellationToken cancellationToken = default)
    {
        var directPaid = await db.Orders.AsNoTracking().AnyAsync(
            o => (o.ProductType == ProductType.PersonalDeepReport || o.ProductType == ProductType.PersonalPlusCoupleBundle) &&
                 o.TargetId == shareCode &&
                 o.Status == OrderStatus.Paid &&
                 o.VisitorToken == visitorToken,
            cancellationToken);

        if (directPaid) return true;

        var passExpiry = await GetActivePassExpiryAsync(visitorToken, cancellationToken);
        if (passExpiry is null) return false;

        return await db.TestSessions.AsNoTracking()
            .AnyAsync(s => s.ShareCode == shareCode && s.VisitorToken == visitorToken, cancellationToken);
    }

    public async Task<bool> IsAttachmentUnlockedAsync(
        string shareCode,
        string visitorToken,
        CancellationToken cancellationToken = default)
    {
        var directPaid = await db.Orders.AsNoTracking().AnyAsync(
            o => o.ProductType == ProductType.AttachmentDeepReport &&
                 o.TargetId == shareCode &&
                 o.Status == OrderStatus.Paid &&
                 o.VisitorToken == visitorToken,
            cancellationToken);

        if (directPaid) return true;

        var passExpiry = await GetActivePassExpiryAsync(visitorToken, cancellationToken);
        if (passExpiry is null) return false;

        return await db.AttachmentSessions.AsNoTracking()
            .AnyAsync(s => s.ShareCode == shareCode && s.VisitorToken == visitorToken, cancellationToken);
    }

    public async Task<VisitorEntitlementSnapshot> GetSnapshotAsync(
        string visitorToken,
        CancellationToken cancellationToken = default)
    {
        var passExpiry = await GetActivePassExpiryAsync(visitorToken, cancellationToken);
        var vouchers = await CountRemainingCoupleVouchersAsync(visitorToken, cancellationToken);
        var (total, used, remaining) = await GetStrategistQuotaAsync(visitorToken, cancellationToken);
        var accountKey = await db.UserPasskeys.AsNoTracking()
            .Where(p => p.PrimaryVisitorToken == visitorToken)
            .Select(p => p.AccountKey)
            .FirstOrDefaultAsync(cancellationToken);

        return new VisitorEntitlementSnapshot(
            passExpiry is not null,
            passExpiry,
            vouchers,
            total,
            used,
            remaining,
            accountKey);
    }
}
