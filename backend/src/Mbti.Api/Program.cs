using System.Text.Json.Serialization;
using Mbti.Api.Services;
using Mbti.Application.Services;
using Mbti.Domain.Interfaces;
using Mbti.Infrastructure.Ai;
using Mbti.Infrastructure.Payments;
using Mbti.Infrastructure.Persistence;
using Mbti.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

var rawConn = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=mbti.db";
var dbPath = Path.Combine(AppContext.BaseDirectory, "mbti.db");
var connString = rawConn.Contains("mbti.db", StringComparison.OrdinalIgnoreCase)
    ? $"Data Source={dbPath}"
    : rawConn;

builder.Services.AddDbContext<MbtiDbContext>(options =>
    options.UseSqlite(connString));

builder.Services.AddHttpClient();
builder.Services.AddSingleton<PsychometricScoringService>();
builder.Services.AddSingleton<IReportGenerator, TemplateReportGenerator>();
builder.Services.AddScoped<EntitlementService>();
builder.Services.AddScoped<IAiInsightService, OpenAiCompatibleInsightService>();

var paymentProvider = builder.Configuration["Payment:Provider"] ?? "Mock";
if (string.Equals(paymentProvider, "Lantu", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IPaymentGateway, LantuPayGateway>();
}
else if (string.Equals(paymentProvider, "WeChatV3", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IPaymentGateway, WeChatPayV3Gateway>();
}
else
{
    builder.Services.AddScoped<IPaymentGateway, MockPaymentGateway>();
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173",
                "https://mbti.yourapp.site",
                "http://mbti.yourapp.site")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MbtiDbContext>();
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA busy_timeout=5000;");
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS AiFollowUps (
            Id TEXT NOT NULL CONSTRAINT PK_AiFollowUps PRIMARY KEY,
            ShareCode TEXT NOT NULL,
            VisitorToken TEXT NOT NULL,
            Question TEXT NOT NULL,
            Answer TEXT NOT NULL,
            IsFallback INTEGER NOT NULL,
            CreatedAt TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_AiFollowUps_ShareCode_VisitorToken ON AiFollowUps (ShareCode, VisitorToken);

        CREATE TABLE IF NOT EXISTS RedeemCodes (
            Id TEXT NOT NULL CONSTRAINT PK_RedeemCodes PRIMARY KEY,
            Code TEXT NOT NULL,
            ProductType INTEGER NOT NULL,
            BatchNote TEXT NULL,
            IsUsed INTEGER NOT NULL,
            UsedByVisitorToken TEXT NULL,
            UsedTargetId TEXT NULL,
            UsedOrderNo TEXT NULL,
            CreatedAt TEXT NOT NULL,
            UsedAt TEXT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS IX_RedeemCodes_Code ON RedeemCodes (Code);

        CREATE TABLE IF NOT EXISTS SupportTickets (
            Id TEXT NOT NULL CONSTRAINT PK_SupportTickets PRIMARY KEY,
            VisitorToken TEXT NOT NULL,
            OrderNo TEXT NULL,
            Contact TEXT NOT NULL,
            Category TEXT NOT NULL,
            Content TEXT NOT NULL,
            Status TEXT NOT NULL,
            AdminNote TEXT NULL,
            CreatedAt TEXT NOT NULL,
            ResolvedAt TEXT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_SupportTickets_Status_CreatedAt ON SupportTickets (Status, CreatedAt);

        CREATE TABLE IF NOT EXISTS FunnelEvents (
            Id TEXT NOT NULL CONSTRAINT PK_FunnelEvents PRIMARY KEY,
            VisitorToken TEXT NOT NULL,
            EventName TEXT NOT NULL,
            Channel TEXT NULL,
            TargetId TEXT NULL,
            CreatedAt TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_FunnelEvents_EventName_CreatedAt ON FunnelEvents (EventName, CreatedAt);
        CREATE INDEX IF NOT EXISTS IX_FunnelEvents_Channel ON FunnelEvents (Channel);

        CREATE TABLE IF NOT EXISTS UserPasskeys (
            Id TEXT NOT NULL CONSTRAINT PK_UserPasskeys PRIMARY KEY,
            AccountKey TEXT NOT NULL,
            Salt TEXT NOT NULL,
            PinHash TEXT NOT NULL,
            PrimaryVisitorToken TEXT NOT NULL,
            CreatedAt TEXT NOT NULL,
            LastLoginAt TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS IX_UserPasskeys_AccountKey ON UserPasskeys (AccountKey);
        CREATE INDEX IF NOT EXISTS IX_UserPasskeys_PrimaryVisitorToken ON UserPasskeys (PrimaryVisitorToken);

        CREATE TABLE IF NOT EXISTS AttachmentSessions (
            Id TEXT NOT NULL CONSTRAINT PK_AttachmentSessions PRIMARY KEY,
            ShareCode TEXT NOT NULL,
            VisitorToken TEXT NOT NULL,
            Nickname TEXT NULL,
            AnswersJson TEXT NOT NULL,
            AttachmentStyle TEXT NOT NULL,
            AnxietyScore INTEGER NOT NULL,
            AvoidanceScore INTEGER NOT NULL,
            PrimaryLoveLanguage TEXT NOT NULL,
            ScoresJson TEXT NOT NULL,
            LinkedMbtiShareCode TEXT NULL,
            Channel TEXT NULL,
            CreatedAt TEXT NOT NULL
        );
        CREATE UNIQUE INDEX IF NOT EXISTS IX_AttachmentSessions_ShareCode ON AttachmentSessions (ShareCode);
        CREATE INDEX IF NOT EXISTS IX_AttachmentSessions_VisitorToken ON AttachmentSessions (VisitorToken);

        CREATE TABLE IF NOT EXISTS StrategistSessions (
            Id TEXT NOT NULL CONSTRAINT PK_StrategistSessions PRIMARY KEY,
            VisitorToken TEXT NOT NULL,
            MyProfileSummary TEXT NULL,
            OpponentLabel TEXT NULL,
            OpponentMbti TEXT NULL,
            Scenario TEXT NOT NULL,
            AnalysisJson TEXT NOT NULL,
            IsFallback INTEGER NOT NULL,
            CreatedAt TEXT NOT NULL
        );
        CREATE INDEX IF NOT EXISTS IX_StrategistSessions_VisitorToken ON StrategistSessions (VisitorToken);
        """);
    await EnsureColumnExistsAsync(db, "TestSessions", "Channel", "TEXT");
    await EnsureColumnExistsAsync(db, "Orders", "Channel", "TEXT");
    await EnsureColumnExistsAsync(db, "CompatibilityRecords", "RelationTag", "TEXT");
    await QuestionnaireSeeder.SeedAsync(db);
}

app.UseCors("FrontendPolicy");
app.MapControllers();

app.Run();

static async Task EnsureColumnExistsAsync(MbtiDbContext db, string tableName, string columnName, string columnType)
{
    var conn = db.Database.GetDbConnection();
    var shouldClose = conn.State != System.Data.ConnectionState.Open;
    if (shouldClose)
    {
        await conn.OpenAsync();
    }
    try
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({tableName});";
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var existingName = reader["name"]?.ToString();
            if (string.Equals(existingName, columnName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }
        using var alterCmd = conn.CreateCommand();
        alterCmd.CommandText = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {columnType};";
        await alterCmd.ExecuteNonQueryAsync();
    }
    finally
    {
        if (shouldClose)
        {
            await conn.CloseAsync();
        }
    }
}
