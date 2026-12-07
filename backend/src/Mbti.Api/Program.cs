using System.Text.Json.Serialization;
using Mbti.Application.Services;
using Mbti.Domain.Interfaces;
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

builder.Services.AddSingleton<PsychometricScoringService>();
builder.Services.AddSingleton<IReportGenerator, TemplateReportGenerator>();
builder.Services.AddScoped<IPaymentGateway, MockPaymentGateway>();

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
    await QuestionnaireSeeder.SeedAsync(db);
}

app.UseCors("FrontendPolicy");
app.MapControllers();

app.Run();
