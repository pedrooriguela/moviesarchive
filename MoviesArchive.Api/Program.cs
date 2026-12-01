using MoviesArchive.Infra.Database;
using MoviesArchive.Infra.Repositories;
using Microsoft.EntityFrameworkCore;
using MoviesArchive.Domain.Services;
using MoviesArchive.Domain.Interfaces;
using MoviesArchive.Infra.Services;
using MoviesArchive.Infra.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using MoviesArchive.Domain.Common;
using MoviesArchive.Domain.Models.Users;
using MoviesArchive.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>()!;
var postgresSettings = builder.Configuration.GetSection("PostgresSettings").Get<PostgresSettings>()!;

builder.Services.AddDbContext<MoviesArchiveDbContext>(options =>
    options.UseNpgsql(postgresSettings.ConnectionString));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key))
        };
    });


builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserLoginService, UserLoginService>();
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<IAuthTokenService, AuthTokenService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddScoped<IAccountDeletionService, AccountDeletionService>();
builder.Services.AddScoped<IMovieListRepository, MovieListRepository>();
builder.Services.AddScoped<IMovieListService, MovieListService>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IMovieCatalogService, MovieCatalogService>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IReviewInteractionRepository, ReviewInteractionRepository>();
builder.Services.AddScoped<IReviewInteractionService, ReviewInteractionService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IWatchlistRepository, WatchlistRepository>();
builder.Services.AddScoped<IWatchlistService, WatchlistService>();
builder.Services.AddScoped<IWatchHistoryRepository, WatchHistoryRepository>();
builder.Services.AddScoped<IWatchHistoryService, WatchHistoryService>();
builder.Services.AddScoped<ViewerContext>();
builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<IMovieAdminService, MovieAdminService>();
builder.Services.AddScoped<IPlatformStatsRepository, PlatformStatsRepository>();
builder.Services.AddScoped<IPlatformStatsService, PlatformStatsService>();
builder.Services.AddScoped<ISocialRepository, SocialRepository>();
builder.Services.AddScoped<ISocialService, SocialService>();
builder.Services.AddScoped<IProfilePreferencesRepository, ProfilePreferencesRepository>();
builder.Services.AddScoped<IAuthorizationHandler, AdminRequirementHandler>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              // Necessário para o navegador aceitar e enviar o cookie do refresh token
              .AllowCredentials());
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("support-message", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 3,
            Window = TimeSpan.FromMinutes(15),
            QueueLimit = 0,
            AutoReplenishment = true,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        }));
});

// Endpoints do painel do administrador: [Authorize(Policy = AdminPolicy.Name)]
builder.Services.AddAuthorization(options =>
    options.AddPolicy(AdminPolicy.Name, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new AdminRequirement())));
builder.Services.AddControllers();
builder.Services.AddOpenApi();          

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                   
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "MoviesArchive API v1");
    });
}

app.UseRouting();
app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Idade de quem está pedindo: os filtros globais de filmes escondem o que estiver acima dela.
// Lê do banco a cada requisição (e não do token) para valer já no dia do aniversário.
app.Use(async (context, next) =>
{
    var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue("sub");
    if (Guid.TryParse(value, out var userId))
    {
        var user = await context.RequestServices.GetRequiredService<IUserRepository>().GetByIdAsync(userId);
        context.RequestServices.GetRequiredService<ViewerContext>()
            .Set(userId, user?.MaxAgeRatingOn(BirthDates.Today()));
    }

    await next();
});
app.MapControllers();

app.Run();
