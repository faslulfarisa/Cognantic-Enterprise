using Cognantic.API.BackgroundServices;
using Cognantic.API.Services;
using Cognantic.Application.Common.Interfaces;   // IEmailService
using Cognantic.Infrastructure.Persistence;
using Cognantic.Infrastructure.Services;          // EmailSettings + SmtpEmailService
using Microsoft.EntityFrameworkCore;
using Cognantic.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Cognantic.Application.Features.Auth;
using Cognantic.API.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// 1. Database
builder.Services.AddDbContext<CognanticDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<ICognanticDbContext>(provider =>
       provider.GetRequiredService<CognanticDbContext>());

// ASP.NET Core Identity
builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan =
        TimeSpan.FromMinutes(15);

    options.SignIn.RequireConfirmedEmail = true;
})
.AddEntityFrameworkStores<CognanticDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme =
        IdentityConstants.ApplicationScheme;

    options.DefaultSignInScheme =
        IdentityConstants.ApplicationScheme;
})
.AddIdentityCookies();

builder.Services.AddScoped<SessionCookieEvents>();
builder.Services.AddScoped<IdentitySessionService>();
builder.Services.AddScoped<PasswordRecoveryService>();
builder.Services.AddScoped<StaffGrantService>();
builder.Services.AddScoped<IClinicAdministrationScope>(
    provider => provider.GetRequiredService<StaffGrantService>());
// Disable external recovery delivery by default
builder.Services.AddScoped<
    IRecoveryTokenDelivery,
    DisabledRecoveryTokenDelivery>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "__Host-Cognantic.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";

    options.ExpireTimeSpan =
        SessionCookieEvents.SessionLifetime;

    options.SlidingExpiration = false;

    options.EventsType = typeof(SessionCookieEvents);
});

// Require authentication by default for protected endpoints
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Anti-forgery protection
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "__Host-Cognantic.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
});

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    options.AddPolicy("AuthRequests", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",

            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddScoped<
    LegacyIdentityReconciliationService>();

// 2. Email — binds appsettings "Email" section to Infrastructure.Services.EmailSettings
//    (NOT Application.Common.EmailSettings — that class no longer exists)
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("Email"));

// Register the concrete implementation against the Application interface
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddHttpClient<ZoomService>();
// builder.Services.AddHostedService<MeetLinkDispatcher>();


// 3. MediatR
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(
        typeof(Cognantic.Application.Features.Auth.LoginHandler).Assembly));

// 4. Controllers + camelCase JSON + anti-forgery validation
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(
        new AutoValidateAntiforgeryTokenAttribute());
})
.AddJsonOptions(opts =>
    opts.JsonSerializerOptions.PropertyNamingPolicy =
        System.Text.Json.JsonNamingPolicy.CamelCase);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 5. CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowViteApp", policy =>
        policy.WithOrigins(
                "http://localhost:5173",
                "https://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Cognantic API v1"));
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseCors("AllowViteApp");

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();