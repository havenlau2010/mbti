using Mbti.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Mbti.Infrastructure.Persistence;

public class MbtiDbContext(DbContextOptions<MbtiDbContext> options) : DbContext(options)
{
    public DbSet<Questionnaire> Questionnaires => Set<Questionnaire>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<TestSession> TestSessions => Set<TestSession>();
    public DbSet<CompatibilityRecord> CompatibilityRecords => Set<CompatibilityRecord>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<AiFollowUp> AiFollowUps => Set<AiFollowUp>();
    public DbSet<RedeemCodeItem> RedeemCodes => Set<RedeemCodeItem>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<FunnelEvent> FunnelEvents => Set<FunnelEvent>();
    public DbSet<UserPasskey> UserPasskeys => Set<UserPasskey>();
    public DbSet<AttachmentSession> AttachmentSessions => Set<AttachmentSession>();
    public DbSet<StrategistSession> StrategistSessions => Set<StrategistSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Questionnaire>(entity =>
        {
            entity.HasIndex(q => q.Code).IsUnique();
            entity.HasMany(q => q.Questions)
                .WithOne(x => x.Questionnaire)
                .HasForeignKey(x => x.QuestionnaireId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TestSession>(entity =>
        {
            entity.HasIndex(s => s.ShareCode).IsUnique();
            entity.HasIndex(s => s.VisitorToken);
        });

        modelBuilder.Entity<CompatibilityRecord>(entity =>
        {
            entity.HasIndex(c => c.InviteCode).IsUnique();
            entity.HasOne(c => c.InitiatorSession)
                .WithMany()
                .HasForeignKey(c => c.InitiatorSessionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(c => c.PartnerSession)
                .WithMany()
                .HasForeignKey(c => c.PartnerSessionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasIndex(o => o.OrderNo).IsUnique();
            entity.HasIndex(o => o.VisitorToken);
            entity.HasIndex(o => new { o.TargetId, o.ProductType, o.Status });
        });

        modelBuilder.Entity<AiFollowUp>(entity =>
        {
            entity.HasIndex(x => new { x.ShareCode, x.VisitorToken });
        });

        modelBuilder.Entity<RedeemCodeItem>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
        });

        modelBuilder.Entity<FunnelEvent>(entity =>
        {
            entity.HasIndex(x => new { x.EventName, x.CreatedAt });
            entity.HasIndex(x => x.Channel);
        });

        modelBuilder.Entity<UserPasskey>(entity =>
        {
            entity.HasIndex(x => x.AccountKey).IsUnique();
            entity.HasIndex(x => x.PrimaryVisitorToken);
        });

        modelBuilder.Entity<AttachmentSession>(entity =>
        {
            entity.HasIndex(x => x.ShareCode).IsUnique();
            entity.HasIndex(x => x.VisitorToken);
        });

        modelBuilder.Entity<StrategistSession>(entity =>
        {
            entity.HasIndex(x => x.VisitorToken);
        });

        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            var dtoConverter = new DateTimeOffsetToStringConverter();
            var nullableDtoConverter = new ValueConverter<DateTimeOffset?, string?>(
                v => v.HasValue ? v.Value.ToUniversalTime().ToString("O") : null,
                v => string.IsNullOrWhiteSpace(v) ? null : DateTimeOffset.Parse(v));

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var prop in entityType.GetProperties())
                {
                    if (prop.ClrType == typeof(DateTimeOffset))
                    {
                        prop.SetValueConverter(dtoConverter);
                    }
                    else if (prop.ClrType == typeof(DateTimeOffset?))
                    {
                        prop.SetValueConverter(nullableDtoConverter);
                    }
                }
            }
        }
    }
}
