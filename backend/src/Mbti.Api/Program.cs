using System.Text.Json.Serialization;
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
builder.Services.AddScoped<IAiInsightService, OpenAiCompatibleInsightService>();

var paymentProvider = builder.Configuration["Payment:Provider"] ?? "Mock";
if (string.Equals(paymentProvider, "WeChatV3", StringComparison.OrdinalIgnoreCase))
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
        """);
    await QuestionnaireSeeder.SeedAsync(db);
}

app.UseCors("FrontendPolicy");
app.MapControllers();

app.Run();
