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
using Cognantic.Domain.Entities;
// Explicit operator provisioning command
// Explicit operator commands
var provisionOrganization =
    args.Length == 1 &&
    args[0] == "--provision-organization";

var verifySyntheticAdmin =
    args.Length == 1 &&
    args[0] == "--verify-synthetic-admin";

var issueSyntheticEnrollment =
    args.Length == 1 &&
    args[0] == "--issue-synthetic-enrollment";

var reissueSyntheticAdminGrant =
    args.Length == 1 &&
    args[0] == "--reissue-synthetic-admin-grant";

var provisionSyntheticClinician =
    args.Length == 1 &&
    args[0] == "--provision-synthetic-clinician";
var provisionSyntheticBranchStaff =
    args.Length == 1 &&
    args[0] == "--provision-synthetic-branch-staff";
var reconcileSyntheticLegacy =
args.Length == 1 &&
args[0] == "--reconcile-synthetic-legacy";
var verifySyntheticLegacyPatient =
    args.Length == 1 &&
    args[0] == "--verify-synthetic-legacy-patient";
    var issueSyntheticLegacyActivation =
    args.Length == 1 &&
    args[0] == "--issue-synthetic-legacy-activation";
var provisionSyntheticQualificationPatient =
    args.Length == 1 &&
    args[0] == "--provision-synthetic-qualification-patient";

var issueSyntheticQualificationPatientEnrollment =
    args.Length == 1 &&
    args[0] == "--issue-synthetic-qualification-patient-enrollment";

var issueSyntheticQualificationPasswordReset =
    args.Length == 1 &&
    args[0] == "--issue-synthetic-qualification-password-reset";

var revokeSyntheticQualificationAdminGrant =
    args.Length == 1 &&
    args[0] == "--revoke-synthetic-qualification-admin-grant";

var operatorCommand =
    provisionOrganization ||
    verifySyntheticAdmin ||
    issueSyntheticEnrollment ||
    reissueSyntheticAdminGrant ||
  provisionSyntheticClinician ||
provisionSyntheticBranchStaff ||
reconcileSyntheticLegacy ||
verifySyntheticLegacyPatient ||
issueSyntheticLegacyActivation ||
    provisionSyntheticQualificationPatient ||
    issueSyntheticQualificationPatientEnrollment ||
    issueSyntheticQualificationPasswordReset ||
    revokeSyntheticQualificationAdminGrant;
if (args.Any(arg =>
        string.Equals(
            arg,
            "--provision-organization",
            StringComparison.OrdinalIgnoreCase) ||
        string.Equals(
            arg,
            "--verify-synthetic-admin",
            StringComparison.OrdinalIgnoreCase) ||
       string.Equals(
    arg,
    "--issue-synthetic-enrollment",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--reissue-synthetic-admin-grant",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--provision-synthetic-clinician",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--provision-synthetic-branch-staff",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--reconcile-synthetic-legacy",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--verify-synthetic-legacy-patient",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--issue-synthetic-legacy-activation",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--provision-synthetic-qualification-patient",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--issue-synthetic-qualification-patient-enrollment",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--issue-synthetic-qualification-password-reset",
    StringComparison.OrdinalIgnoreCase) ||
string.Equals(
    arg,
    "--revoke-synthetic-qualification-admin-grant",
    StringComparison.OrdinalIgnoreCase)) &&
    !operatorCommand)
{
    throw new InvalidOperationException(
        "Invalid operator command.");
}

var builder = WebApplication.CreateBuilder(
    operatorCommand
        ? Array.Empty<string>()
        : args);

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

// Controlled operator entry point
if (operatorCommand)
{
    // Production provisioning remains disabled pending
    // approval of operator authority and identity assurance.
    if (!app.Environment.IsDevelopment() ||
        !OperatingSystem.IsWindows() ||
        Console.IsInputRedirected)
    {
        throw new InvalidOperationException(
            "Provisioning is restricted to interactive P01 qualification.");
    }

    await using var scope =
        app.Services.CreateAsyncScope();

    var db = scope.ServiceProvider
        .GetRequiredService<CognanticDbContext>();

    var connection = db.Database.GetDbConnection();

    // Restrict each operator command to its qualification database.
  var expectedDatabase =
    reconcileSyntheticLegacy ||
    verifySyntheticLegacyPatient ||
    issueSyntheticLegacyActivation ||
    provisionSyntheticQualificationPatient ||
    issueSyntheticQualificationPatientEnrollment ||
    issueSyntheticQualificationPasswordReset
        ? "CognanticP01_Upgrade"
        : "CognanticP01_Clean";


    if (!string.Equals(
            connection.DataSource,
            @".\SQLEXPRESS",
            StringComparison.OrdinalIgnoreCase) ||
        !string.Equals(
            connection.Database,
            expectedDatabase,
            StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            $"Only {expectedDatabase} is permitted.");
    }
    if ((await db.Database.GetPendingMigrationsAsync()).Any())
{
    throw new InvalidOperationException(
        "Pending database migrations detected.");
}

    // Identify the local test operator for audit correlation
    using var operatorIdentity =
        System.Security.Principal.WindowsIdentity.GetCurrent();

    var operatorSid = operatorIdentity.User?.Value;

    if (string.IsNullOrWhiteSpace(operatorSid))
    {
        throw new InvalidOperationException(
            "Local operator identity is unavailable.");
    }

    var operatorReference = $"Windows:{operatorSid}";

    if (issueSyntheticQualificationPatientEnrollment ||
        issueSyntheticQualificationPasswordReset)
    {
        const string qualificationEmail =
            "patient2.p01@example.invalid";

        var qualificationContext = scope.ServiceProvider
            .GetRequiredService<ICognanticDbContext>();

        var qualificationUserManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var qualificationUser =
            await qualificationUserManager.FindByEmailAsync(
                qualificationEmail);

        if (qualificationUser == null ||
            !qualificationUser.IsActive ||
            !qualificationUser.EmailConfirmed ||
            !qualificationUser.LockoutEnabled ||
            qualificationUser.TwoFactorEnabled ||
            (issueSyntheticQualificationPasswordReset
                ? qualificationUser.RequiresEnrollment ||
                  qualificationUser.PasswordHash == null
                : !qualificationUser.RequiresEnrollment ||
                  qualificationUser.PasswordHash != null))
        {
            throw new InvalidOperationException(
                "Synthetic qualification patient is not eligible.");
        }

        if (await qualificationContext.LegacyIdentityMappings.AnyAsync(m =>
                m.IdentityUserId == qualificationUser.Id) ||
            await qualificationContext.StaffRoleGrants.AnyAsync(g =>
                g.IdentityUserId == qualificationUser.Id))
        {
            throw new InvalidOperationException(
                "Unexpected qualification patient permissions.");
        }

        var qualificationSharedClinic =
            await qualificationContext.Organizations
                .SingleOrDefaultAsync(o =>
                    o.Name == "P01 Upgrade Qualification Clinic" &&
                    o.CreatedBy == operatorReference &&
                    o.IsActive);

        var qualificationSeparateClinic =
            await qualificationContext.Organizations
                .SingleOrDefaultAsync(o =>
                    o.Name == "P01 Isolation Qualification Clinic" &&
                    o.CreatedBy == operatorReference &&
                    o.IsActive);

        if (qualificationSharedClinic == null ||
            qualificationSeparateClinic == null)
        {
            throw new InvalidOperationException(
                "Approved qualification clinics required.");
        }

        var qualificationLinks =
            await qualificationContext.ClinicPatientIdentities
                .Where(p =>
                    p.IdentityUserId == qualificationUser.Id &&
                    p.LegacyPatientId == null &&
                    p.CreatedBy == operatorReference &&
                    p.IsActive)
                .ToListAsync();

        if (qualificationLinks.Count != 2 ||
            !qualificationLinks.Any(p =>
                p.OrganizationId == qualificationSharedClinic.Id) ||
            !qualificationLinks.Any(p =>
                p.OrganizationId == qualificationSeparateClinic.Id))
        {
            throw new InvalidOperationException(
                "Approved qualification associations required.");
        }

        var qualificationAudit =
            await qualificationContext.SecurityAuditEvents
                .SingleOrDefaultAsync(a =>
                    a.ResourceId == qualificationUser.Id &&
                    a.OrganizationId == qualificationSharedClinic.Id &&
                    a.Action == "SyntheticIdentityVerification" &&
                    a.ResourceType == "IdentityUser" &&
                    a.Outcome == AuditOutcome.Succeeded);

        if (qualificationAudit == null)
        {
            throw new InvalidOperationException(
                "Synthetic verification audit required.");
        }

        foreach (var qualificationLink in qualificationLinks)
        {
            if (!await qualificationContext.SecurityAuditEvents.AnyAsync(a =>
                a.ResourceId == qualificationLink.Id &&
                a.OrganizationId == qualificationLink.OrganizationId &&
                a.Action == "SyntheticPatientIdentityLinked" &&
                a.Outcome == AuditOutcome.Succeeded &&
                a.CorrelationId == qualificationAudit.CorrelationId))
            {
                throw new InvalidOperationException(
                    "Qualification association audit required.");
            }
        }

        if (issueSyntheticQualificationPasswordReset)
        {
            Console.Write(
                "Type ISSUE P01 SYNTHETIC PASSWORD RESET to continue: ");

            if (Console.ReadLine() !=
                "ISSUE P01 SYNTHETIC PASSWORD RESET")
            {
                Console.WriteLine("Synthetic password reset cancelled.");
                return;
            }

            var qualificationResetDelivery =
                new SyntheticClipboardRecoveryTokenDelivery(
                    app.Environment,
                    connection,
                    qualificationPatientPasswordReset: true);

            if (!qualificationResetDelivery.IsAvailable)
            {
                throw new InvalidOperationException(
                    "Synthetic password reset delivery unavailable.");
            }

            var qualificationResetService = scope.ServiceProvider
                .GetRequiredService<PasswordRecoveryService>();

            var qualificationResetChallenge =
                await qualificationResetService.CreateChallengeAsync(
                    qualificationEmail);

            if (qualificationResetChallenge == null)
            {
                throw new InvalidOperationException(
                    "Synthetic password reset challenge unavailable.");
            }

            bool qualificationResetDelivered;

            try
            {
                qualificationResetDelivered =
                    await qualificationResetDelivery.DeliverAsync(
                        qualificationResetChallenge);
            }
            catch
            {
                await qualificationResetService
                    .RevokeUndeliveredChallengeAsync(
                        qualificationResetChallenge.ChallengeId);

                throw;
            }

            if (!qualificationResetDelivered)
            {
                await qualificationResetService
                    .RevokeUndeliveredChallengeAsync(
                        qualificationResetChallenge.ChallengeId);

                throw new InvalidOperationException(
                    "Synthetic password reset delivery failed.");
            }

            Console.WriteLine(
                "Secure synthetic password reset challenge delivered.");

            return;
        }

        Console.Write(
            "Type ISSUE P01 SECOND PATIENT ENROLLMENT to continue: ");

        if (Console.ReadLine() !=
            "ISSUE P01 SECOND PATIENT ENROLLMENT")
        {
            Console.WriteLine("Synthetic enrollment cancelled.");
            return;
        }

        var qualificationDelivery =
            new SyntheticClipboardRecoveryTokenDelivery(
                app.Environment,
                connection,
                qualificationPatientEnrollment: true);

        var qualificationRecoveryService = scope.ServiceProvider
            .GetRequiredService<PasswordRecoveryService>();

        var qualificationIssued =
            await qualificationRecoveryService
                .IssueEnrollmentChallengeAsync(
                    qualificationUser.Id,
                    RecoveryPurpose.AccountEnrollment,
                    null,
                    qualificationDelivery);

        if (!qualificationIssued)
        {
            throw new InvalidOperationException(
                "Qualification enrollment challenge could not be delivered.");
        }

        Console.WriteLine(
            "Secure synthetic qualification enrollment challenge delivered.");

        return;
    }

    if (provisionSyntheticQualificationPatient)
    {
        const string secondEmail =
            "patient2.p01@example.invalid";

        var secondContext = scope.ServiceProvider
            .GetRequiredService<ICognanticDbContext>();

        var secondUserManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        await using var secondTransaction =
            await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        var secondExistingPatient =
            await secondUserManager.FindByEmailAsync(
                "patient.p01@example.invalid");

        var secondExistingClinic =
            await secondContext.Organizations
                .SingleOrDefaultAsync(o =>
                    o.Id == Guid.Parse(
                        "5B170BF6-6251-445D-AE07-8A18C6223B3C") &&
                    o.Name == "P01 Upgrade Qualification Clinic" &&
                    o.CreatedBy == operatorReference &&
                    o.IsActive);

        if (secondExistingPatient == null ||
            !secondExistingPatient.IsActive ||
            !secondExistingPatient.EmailConfirmed ||
            secondExistingPatient.RequiresEnrollment ||
            secondExistingPatient.PasswordHash == null ||
            secondExistingClinic == null ||
            await secondUserManager.Users.CountAsync() != 1 ||
            await secondContext.Organizations.CountAsync() != 1 ||
            await secondContext.ClinicPatientIdentities.CountAsync() != 1 ||
            await secondContext.StaffRoleGrants.AnyAsync() ||
            await secondContext.Users.CountAsync() != 2 ||
            !await secondContext.Users.AnyAsync(u =>
                u.Email == "patient.p01@example.invalid") ||
            !await secondContext.Users.AnyAsync(u =>
                u.Email == "clinician.p01@example.invalid"))
        {
            throw new InvalidOperationException(
                "Unexpected P01 qualification state.");
        }

        if (!await secondContext.ClinicPatientIdentities.AnyAsync(p =>
            p.OrganizationId == secondExistingClinic.Id &&
            p.IdentityUserId == secondExistingPatient.Id &&
            p.LegacyPatientId != null &&
            p.IsActive &&
            secondContext.LegacyIdentityMappings.Any(m =>
                m.IdentityUserId == p.IdentityUserId &&
                m.LegacyPatientId == p.LegacyPatientId &&
                m.Status == LegacyIdentityStatus.Verified &&
                m.VerifiedAtUtc != null &&
                m.IsActive)))
        {
            throw new InvalidOperationException(
                "Verified first patient fixture required.");
        }

        Console.Write(
            "Type PROVISION P01 SECOND PATIENT to continue: ");

        if (Console.ReadLine() != "PROVISION P01 SECOND PATIENT")
        {
            Console.WriteLine("Synthetic patient provisioning cancelled.");
            return;
        }

        var secondIdentity = new ApplicationUser
        {
            UserName = secondEmail,
            Email = secondEmail,
            FullName = "P01 Synthetic Patient Two",
            IsActive = true,
            EmailConfirmed = false,
            RequiresEnrollment = true,
            LockoutEnabled = true,
            TwoFactorEnabled = false
        };

        var secondCreationResult =
            await secondUserManager.CreateAsync(secondIdentity);

        if (!secondCreationResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Synthetic patient creation failed.");
        }

        var secondConfirmationToken =
            await secondUserManager
                .GenerateEmailConfirmationTokenAsync(secondIdentity);

        var secondConfirmationResult =
            await secondUserManager.ConfirmEmailAsync(
                secondIdentity,
                secondConfirmationToken);

        if (!secondConfirmationResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Synthetic verification failed.");
        }

        var secondTime = DateTimeOffset.UtcNow;
        var secondCorrelation = Guid.NewGuid().ToString("N");

        var secondOrganization = new Organization
        {
            Name = "P01 Isolation Qualification Clinic",
            IsActive = true,
            CreatedBy = operatorReference
        };

        var secondSharedLink = new ClinicPatientIdentity
        {
            OrganizationId = secondExistingClinic.Id,
            IdentityUserId = secondIdentity.Id,
            LegacyPatientId = null,
            IsActive = true,
            CreatedBy = operatorReference
        };

        var secondSeparateLink = new ClinicPatientIdentity
        {
            OrganizationId = secondOrganization.Id,
            IdentityUserId = secondIdentity.Id,
            LegacyPatientId = null,
            IsActive = true,
            CreatedBy = operatorReference
        };

        secondContext.Organizations.Add(secondOrganization);

        secondContext.ClinicPatientIdentities.AddRange(
            secondSharedLink,
            secondSeparateLink);

        await secondContext.SaveChangesAsync(
            CancellationToken.None);

        secondContext.SecurityAuditEvents.AddRange(
            new SecurityAuditEvent
            {
                OccurredAtUtc = secondTime,
                OrganizationId = secondExistingClinic.Id,
                Action = "SyntheticIdentityVerification",
                ResourceType = "IdentityUser",
                ResourceId = secondIdentity.Id,
                Outcome = AuditOutcome.Succeeded,
                CorrelationId = secondCorrelation
            },
            new SecurityAuditEvent
            {
                OccurredAtUtc = secondTime,
                OrganizationId = secondOrganization.Id,
                Action = "SyntheticQualificationClinicCreated",
                ResourceType = "Organization",
                ResourceId = secondOrganization.Id,
                ResourceVersion = secondOrganization.RowVersion,
                Outcome = AuditOutcome.Succeeded,
                CorrelationId = secondCorrelation
            },
            new SecurityAuditEvent
            {
                OccurredAtUtc = secondTime,
                OrganizationId = secondSharedLink.OrganizationId,
                Action = "SyntheticPatientIdentityLinked",
                ResourceType = "ClinicPatientIdentity",
                ResourceId = secondSharedLink.Id,
                ResourceVersion = secondSharedLink.RowVersion,
                Outcome = AuditOutcome.Succeeded,
                CorrelationId = secondCorrelation
            },
            new SecurityAuditEvent
            {
                OccurredAtUtc = secondTime,
                OrganizationId = secondSeparateLink.OrganizationId,
                Action = "SyntheticPatientIdentityLinked",
                ResourceType = "ClinicPatientIdentity",
                ResourceId = secondSeparateLink.Id,
                ResourceVersion = secondSeparateLink.RowVersion,
                Outcome = AuditOutcome.Succeeded,
                CorrelationId = secondCorrelation
            });

        await secondContext.SaveChangesAsync(
            CancellationToken.None);

        await secondTransaction.CommitAsync();

        Console.WriteLine(
            "Second synthetic qualification patient created.");

        Console.WriteLine(
            $"Audit correlation: {secondCorrelation}");

        Console.WriteLine(
            "Secure enrollment is still required.");

        return;
    }

    if (issueSyntheticLegacyActivation)
{
    const string activationEmail =
        "patient.p01@example.invalid";

    var activationPatientId = Guid.Parse(
        "33333333-3333-4333-8333-333333333333");

    var activationContext = scope.ServiceProvider
        .GetRequiredService<ICognanticDbContext>();

    var activationUserManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var activationUser =
        await activationUserManager.FindByEmailAsync(
            activationEmail);

    if (activationUser == null ||
        !activationUser.IsActive ||
        !activationUser.EmailConfirmed ||
        !activationUser.RequiresEnrollment ||
        !activationUser.LockoutEnabled ||
        activationUser.TwoFactorEnabled ||
        activationUser.PasswordHash != null)
    {
        throw new InvalidOperationException(
            "Synthetic patient is not eligible for activation.");
    }

    var activationMapping =
        await activationContext.LegacyIdentityMappings
            .SingleOrDefaultAsync(m =>
                m.IdentityUserId == activationUser.Id &&
                m.LegacyPatientId == activationPatientId &&
                m.LegacyClinicianId == null &&
                m.Status == LegacyIdentityStatus.Verified &&
                m.VerifiedAtUtc != null &&
                m.IsActive);

    if (activationMapping == null)
    {
        throw new InvalidOperationException(
            "Verified synthetic legacy mapping required.");
    }

    var activationClinicPatient =
        await activationContext.ClinicPatientIdentities
            .SingleOrDefaultAsync(p =>
                p.IdentityUserId == activationUser.Id &&
                p.LegacyPatientId == activationPatientId &&
                p.IsActive &&
                p.CreatedBy == operatorReference &&
                activationContext.Organizations.Any(o =>
                    o.Id == p.OrganizationId &&
                    o.Name == "P01 Upgrade Qualification Clinic" &&
                    o.CreatedBy == operatorReference &&
                    o.IsActive));

    if (activationClinicPatient == null)
    {
        throw new InvalidOperationException(
            "Approved synthetic clinic association required.");
    }

    var verificationAudit =
        await activationContext.SecurityAuditEvents
            .SingleOrDefaultAsync(a =>
                a.ResourceId == activationMapping.Id &&
                a.OrganizationId ==
                    activationClinicPatient.OrganizationId &&
                a.Action == "SyntheticLegacyIdentityVerified" &&
                a.Outcome == AuditOutcome.Succeeded);

    if (verificationAudit == null ||
        !await activationContext.SecurityAuditEvents.AnyAsync(a =>
            a.ResourceId == activationClinicPatient.Id &&
            a.OrganizationId ==
                activationClinicPatient.OrganizationId &&
            a.Action == "SyntheticPatientIdentityLinked" &&
            a.Outcome == AuditOutcome.Succeeded &&
            a.CorrelationId == verificationAudit.CorrelationId))
    {
        throw new InvalidOperationException(
            "Synthetic verification audit evidence required.");
    }

    Console.Write(
        "Type ISSUE P01 LEGACY ACTIVATION to continue: ");

    if (Console.ReadLine() != "ISSUE P01 LEGACY ACTIVATION")
    {
        Console.WriteLine("Legacy activation cancelled.");
        return;
    }

    var activationDelivery =
        new SyntheticClipboardRecoveryTokenDelivery(
            app.Environment,
            connection,
            legacyPatientActivation: true);

    var activationRecoveryService = scope.ServiceProvider
        .GetRequiredService<PasswordRecoveryService>();

    var activationIssued =
        await activationRecoveryService.IssueEnrollmentChallengeAsync(
            activationUser.Id,
            RecoveryPurpose.LegacyActivation,
            activationMapping.Id,
            activationDelivery);

    if (!activationIssued)
    {
        throw new InvalidOperationException(
            "Synthetic legacy activation challenge could not be delivered.");
    }

    Console.WriteLine(
        "Secure synthetic legacy activation challenge delivered.");

    return;
}

    if (verifySyntheticLegacyPatient)
{
    const string patientEmail = "patient.p01@example.invalid";
    const string clinicianEmail = "clinician.p01@example.invalid";

    var legacyPatientId = Guid.Parse(
        "33333333-3333-4333-8333-333333333333");

    var legacyContext = scope.ServiceProvider
        .GetRequiredService<ICognanticDbContext>();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    await using var patientTransaction =
        await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

    // Confirm that only the approved synthetic legacy
    // qualification users are present.
    var fixtureEmails = await legacyContext.Users
        .AsNoTracking()
        .Select(u => u.Email)
        .ToListAsync();

    var approvedEmails = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase)
    {
        patientEmail,
        clinicianEmail
    };

    if (fixtureEmails.Count != approvedEmails.Count ||
        !approvedEmails.SetEquals(
            fixtureEmails.Select(
                email => email?.Trim() ?? string.Empty)))
    {
        throw new InvalidOperationException(
            "Unexpected legacy qualification identities.");
    }

    var legacyUser = await legacyContext.Users
        .SingleOrDefaultAsync(u =>
            u.Email == patientEmail &&
            u.Role == "patient" &&
            u.IsActive);

    if (legacyUser == null)
    {
        throw new InvalidOperationException(
            "Synthetic legacy patient not found.");
    }

    var mapping = await legacyContext.LegacyIdentityMappings
        .SingleOrDefaultAsync(m =>
            m.LegacyUserId == legacyUser.Id &&
            m.LegacyPatientId == legacyPatientId &&
            m.LegacyClinicianId == null &&
            m.Status == LegacyIdentityStatus.PendingVerification &&
            m.IdentityUserId == null &&
            m.VerifiedAtUtc == null &&
            m.IsActive);

    if (mapping == null ||
        !await legacyContext.Patients.AnyAsync(p =>
            p.Id == legacyPatientId &&
            p.UserId == legacyUser.Id &&
            p.IsActive) ||
        await legacyContext.Organizations.AnyAsync() ||
        await legacyContext.ClinicPatientIdentities.AnyAsync() ||
        await legacyContext.StaffRoleGrants.AnyAsync() ||
        await userManager.Users.AnyAsync())
    {
        throw new InvalidOperationException(
            "Unexpected synthetic patient qualification state.");
    }

    Console.Write(
        "Type VERIFY P01 SYNTHETIC PATIENT to continue: ");

    if (Console.ReadLine() != "VERIFY P01 SYNTHETIC PATIENT")
    {
        Console.WriteLine("Synthetic patient verification cancelled.");
        return;
    }

    // Create a framework-managed identity without importing
    // any legacy credentials.
    var identity = new ApplicationUser
    {
        UserName = patientEmail,
        Email = patientEmail,
        FullName = "P01 Synthetic Legacy Patient",
        IsActive = true,
        EmailConfirmed = false,
        RequiresEnrollment = true,
        LockoutEnabled = true,
        TwoFactorEnabled = false
    };

    var creationResult = await userManager.CreateAsync(identity);

    if (!creationResult.Succeeded)
    {
        throw new InvalidOperationException(
            "Synthetic patient identity creation failed.");
    }

    // Simulate identity verification only for the explicitly
    // approved synthetic qualification account.
    var confirmationToken =
        await userManager.GenerateEmailConfirmationTokenAsync(identity);

    var confirmationResult =
        await userManager.ConfirmEmailAsync(
            identity, confirmationToken);

    if (!confirmationResult.Succeeded)
    {
        throw new InvalidOperationException(
            "Synthetic patient identity verification failed.");
    }

    var now = DateTimeOffset.UtcNow;
var patientVerificationCorrelationId =
    Guid.NewGuid().ToString("N");
    var organization = new Organization
    {
        Name = "P01 Upgrade Qualification Clinic",
        IsActive = true,
        CreatedBy = operatorReference
    };

    var clinicPatient = new ClinicPatientIdentity
    {
        OrganizationId = organization.Id,
        IdentityUserId = identity.Id,
        LegacyPatientId = legacyPatientId,
        IsActive = true,
        CreatedBy = operatorReference
    };

    mapping.IdentityUserId = identity.Id;
    mapping.Status = LegacyIdentityStatus.Verified;
    mapping.VerifiedAtUtc = now;

    legacyContext.Organizations.Add(organization);
    legacyContext.ClinicPatientIdentities.Add(clinicPatient);

    await legacyContext.SaveChangesAsync(CancellationToken.None);

    legacyContext.SecurityAuditEvents.AddRange(
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = organization.Id,
            Action = "SyntheticQualificationClinicCreated",
            ResourceType = "Organization",
            ResourceId = organization.Id,
            ResourceVersion = organization.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = patientVerificationCorrelationId
        },
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = organization.Id,
            Action = "SyntheticLegacyIdentityVerified",
            ResourceType = "LegacyIdentityMapping",
            ResourceId = mapping.Id,
            ResourceVersion = mapping.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = patientVerificationCorrelationId
        },
        new SecurityAuditEvent
        {
            OccurredAtUtc = now,
            OrganizationId = organization.Id,
            Action = "SyntheticPatientIdentityLinked",
            ResourceType = "ClinicPatientIdentity",
            ResourceId = clinicPatient.Id,
            ResourceVersion = clinicPatient.RowVersion,
            Outcome = AuditOutcome.Succeeded,
            CorrelationId = patientVerificationCorrelationId
        });

    await legacyContext.SaveChangesAsync(CancellationToken.None);
    await patientTransaction.CommitAsync();

    Console.WriteLine("Synthetic legacy patient verified.");
    Console.WriteLine("Synthetic clinic association created.");
    Console.WriteLine($"Audit correlation: {patientVerificationCorrelationId}");
    Console.WriteLine("Secure enrollment is still required.");

    return;
}
    if (reconcileSyntheticLegacy)
{
    await using var reconciliationTransaction =
        await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

    // Restrict qualification to the two previously verified
    // synthetic legacy fixture accounts.
    var approvedEmails = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase)
    {
        "patient.p01@example.invalid",
        "clinician.p01@example.invalid"
    };

    var legacyContext = scope.ServiceProvider
    .GetRequiredService<ICognanticDbContext>();

var fixtureEmails = await legacyContext.Users
    .AsNoTracking()
    .Select(u => u.Email)
    .ToListAsync();

    if (fixtureEmails.Count != approvedEmails.Count ||
        !approvedEmails.SetEquals(
            fixtureEmails.Select(
                email => email?.Trim() ?? string.Empty)))
    {
        throw new InvalidOperationException(
            "Unexpected legacy qualification identities.");
    }

    Console.Write(
        "Type RECONCILE P01 UPGRADE to continue: ");

    if (Console.ReadLine() != "RECONCILE P01 UPGRADE")
    {
        Console.WriteLine("Reconciliation cancelled.");
        return;
    }

    var reconciliationService = scope.ServiceProvider
        .GetRequiredService<LegacyIdentityReconciliationService>();

    var result = await reconciliationService.ReconcileAsync();

    await reconciliationTransaction.CommitAsync();

    Console.WriteLine("Synthetic legacy reconciliation completed.");
    Console.WriteLine($"Pending verification: {result.Pending}");
    Console.WriteLine($"Needs review: {result.NeedsReview}");
    Console.WriteLine($"Skipped: {result.Skipped}");

    return;
}
    if (provisionSyntheticBranchStaff)
    {
        Console.Write("Synthetic organization administrator email: ");
        var sponsorEmail =
            Console.ReadLine()?.Trim() ?? string.Empty;

        Console.Write("Synthetic staff email: ");
        var branchStaffEmail =
            Console.ReadLine()?.Trim() ?? string.Empty;

        Console.Write("Staff full name: ");
        var staffFullName =
            Console.ReadLine()?.Trim() ?? string.Empty;

        Console.Write("Branch ID: ");

        if (!Guid.TryParse(
                Console.ReadLine()?.Trim(),
                out var targetBranchId) ||
            targetBranchId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "Invalid branch ID.");
        }

        Console.Write("Staff role (2 = BranchAdmin, 3 = Receptionist): ");

        var selectedRole = Console.ReadLine()?.Trim() switch
        {
            "2" => StaffRole.BranchAdmin,
            "3" => StaffRole.Receptionist,
            _ => throw new InvalidOperationException(
                "Unsupported synthetic staff role.")
        };

        var branchStaffGrantService = scope.ServiceProvider
            .GetRequiredService<StaffGrantService>();

        var staffCorrelationId = Guid.NewGuid();

        var staffIdentityId =
            await branchStaffGrantService
                .ProvisionSyntheticBranchStaffAsync(
                    sponsorEmail,
                    branchStaffEmail,
                    staffFullName,
                    targetBranchId,
                    selectedRole,
                    operatorReference,
                    staffCorrelationId);

        if (!staffIdentityId.HasValue)
        {
            throw new InvalidOperationException(
                "Synthetic branch staff provisioning denied.");
        }

        Console.WriteLine(
            "Synthetic branch staff account provisioned successfully.");

        Console.WriteLine(
            $"Audit correlation: {staffCorrelationId:N}");

        Console.WriteLine(
            "Identity verification and secure enrollment remain required.");

        return;
    }
    if (provisionSyntheticClinician)
    {
        Console.Write("Synthetic administrator email: ");

        var administratorEmail =
            Console.ReadLine()?.Trim() ?? string.Empty;

        Console.Write("Synthetic clinician email: ");

        var clinicianEmail =
            Console.ReadLine()?.Trim() ?? string.Empty;

        Console.Write("Clinician display name: ");

        var displayName =
            Console.ReadLine()?.Trim() ?? string.Empty;

        var clinicianGrantService = scope.ServiceProvider
            .GetRequiredService<StaffGrantService>();

        var clinicianCorrelationId = Guid.NewGuid();

        var profileId =
            await clinicianGrantService
                .ProvisionSyntheticClinicianProfileAsync(
                    administratorEmail,
                    clinicianEmail,
                    displayName,
                    operatorReference,
                    clinicianCorrelationId);

        if (!profileId.HasValue)
        {
            throw new InvalidOperationException(
                "Synthetic clinician provisioning denied.");
        }

        Console.WriteLine(
            "Synthetic clinician profile created successfully.");

        Console.WriteLine(
            $"Clinician Profile ID: {profileId.Value}");

        Console.WriteLine(
            $"Audit correlation: {clinicianCorrelationId:N}");

        Console.WriteLine(
            "Identity verification and enrollment remain required.");

        return;
    }
    if (revokeSyntheticQualificationAdminGrant)
    {
        Console.WriteLine(
            "Synthetic administrator: admin-p01-b@example.invalid");

        Console.Write(
            "Type REVOKE P01 ACTIVE ADMIN GRANT to continue: ");

        if (Console.ReadLine() !=
            "REVOKE P01 ACTIVE ADMIN GRANT")
        {
            Console.WriteLine("Synthetic grant revocation cancelled.");
            return;
        }

        var revocationService = scope.ServiceProvider
            .GetRequiredService<StaffGrantService>();

        var revocationCorrelationId = Guid.NewGuid();

        var revokedGrantId =
            await revocationService
                .RevokeSyntheticQualificationAdminGrantAsync(
                    operatorReference,
                    revocationCorrelationId);

        if (!revokedGrantId.HasValue)
        {
            throw new InvalidOperationException(
                "Synthetic active grant revocation denied.");
        }

        Console.WriteLine(
            "Synthetic active administrator grant revoked.");

        Console.WriteLine(
            $"Grant ID: {revokedGrantId.Value}");

        Console.WriteLine(
            $"Audit correlation: {revocationCorrelationId:N}");

        return;
    }

    if (reissueSyntheticAdminGrant)
    {
        Console.Write("Synthetic administrator email: ");

        var reissueEmail =
            Console.ReadLine()?.Trim() ?? string.Empty;

        var grantService = scope.ServiceProvider
            .GetRequiredService<StaffGrantService>();

        var reissueCorrelationId = Guid.NewGuid();

        var replacementGrantId =
            await grantService
                .ReissueExpiredSyntheticAdminGrantAsync(
                    reissueEmail,
                    operatorReference,
                    reissueCorrelationId);

        if (!replacementGrantId.HasValue)
        {
            throw new InvalidOperationException(
                "Synthetic administrator grant reissuance denied.");
        }

        Console.WriteLine(
            "Synthetic administrator grant reissued for 24 hours.");

        Console.WriteLine(
            $"Audit correlation: {reissueCorrelationId:N}");

        return;
    }
    // Issue an enrollment challenge to a verified synthetic administrator
    if (issueSyntheticEnrollment)
    {
        Console.Write("Synthetic administrator email: ");

        var enrollmentEmail =
            Console.ReadLine()?.Trim() ?? string.Empty;

        if (!enrollmentEmail.EndsWith(
                "@example.invalid",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Only synthetic identities are permitted.");
        }

        var enrollmentUserManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var enrollmentUser =
            await enrollmentUserManager.FindByEmailAsync(
                enrollmentEmail);

        if (enrollmentUser == null ||
            !enrollmentUser.IsActive ||
            !enrollmentUser.EmailConfirmed ||
            !enrollmentUser.RequiresEnrollment ||
            enrollmentUser.PasswordHash != null)
        {
            throw new InvalidOperationException(
                "Account is not eligible for enrollment.");
        }

        var enrollmentTime = DateTimeOffset.UtcNow;

        var enrollmentGrant =
        await db.StaffRoleGrants.SingleOrDefaultAsync(g =>
            g.IdentityUserId == enrollmentUser.Id &&
            (
                (g.Role == StaffRole.OrganizationAdmin &&
                 g.BranchId == null) ||

                ((g.Role == StaffRole.BranchAdmin ||
                  g.Role == StaffRole.Receptionist) &&
                 g.BranchId != null &&
                 db.Branches.Any(b =>
                     b.Id == g.BranchId &&
                     b.OrganizationId == g.OrganizationId &&
                     b.IsActive) &&
                 db.SecurityAuditEvents.Any(a =>
                     a.ResourceId == g.Id &&
                     a.OrganizationId == g.OrganizationId &&
                     a.BranchId == g.BranchId &&
                     a.Action == "SyntheticStaffGrantProvisioned" &&
                     a.Outcome == AuditOutcome.Succeeded))
            ) &&
            g.IsActive &&
            g.CreatedBy == operatorReference &&
            g.EffectiveFromUtc <= enrollmentTime &&
            (g.EffectiveToUtc == null ||
             g.EffectiveToUtc > enrollmentTime) &&
            db.Organizations.Any(o =>
                o.Id == g.OrganizationId &&
                o.IsActive));

        if (enrollmentGrant == null ||
            !await db.SecurityAuditEvents.AnyAsync(a =>
                a.ResourceId == enrollmentUser.Id &&
                a.OrganizationId == enrollmentGrant.OrganizationId &&
                a.BranchId == enrollmentGrant.BranchId &&
                a.Action == "SyntheticIdentityVerification" &&
                a.Outcome == AuditOutcome.Succeeded))
        {
            throw new InvalidOperationException(
                "Verified synthetic administrator grant required.");
        }

        var enrollmentDelivery =
            new SyntheticClipboardRecoveryTokenDelivery(
                app.Environment,
                connection);

        var recoveryService = scope.ServiceProvider
            .GetRequiredService<PasswordRecoveryService>();

        var issued =
            await recoveryService.IssueEnrollmentChallengeAsync(
                enrollmentUser.Id,
                RecoveryPurpose.AccountEnrollment,
                null,
                enrollmentDelivery);

        if (!issued)
        {
            throw new InvalidOperationException(
                "Enrollment challenge could not be delivered.");
        }

        Console.WriteLine(
            "Secure synthetic enrollment challenge delivered.");

        return;
    }
    // Synthetic identity verification for P01 qualification only
    if (verifySyntheticAdmin)
    {
        Console.Write("Synthetic administrator email: ");

        var verificationEmail =
            Console.ReadLine()?.Trim() ?? string.Empty;

        if (!verificationEmail.EndsWith(
                "@example.invalid",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Only synthetic identities are permitted.");
        }

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        await using var verificationTransaction =
            await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

        var pendingUser =
            await userManager.FindByEmailAsync(
                verificationEmail);

        if (pendingUser == null ||
            !pendingUser.IsActive ||
            !pendingUser.RequiresEnrollment ||
            pendingUser.EmailConfirmed ||
            pendingUser.PasswordHash != null ||
            !pendingUser.LockoutEnabled ||
            pendingUser.TwoFactorEnabled)
        {
            throw new InvalidOperationException(
                "Account is not eligible for synthetic verification.");
        }

        var verificationTime = DateTimeOffset.UtcNow;
        var pendingGrant =
            await db.StaffRoleGrants.SingleOrDefaultAsync(g =>
                g.IdentityUserId == pendingUser.Id &&
                (
                    (g.Role == StaffRole.OrganizationAdmin &&
                     g.BranchId == null) ||

                    ((g.Role == StaffRole.BranchAdmin ||
                      g.Role == StaffRole.Receptionist) &&
                     g.BranchId != null &&
                     db.Branches.Any(b =>
                         b.Id == g.BranchId &&
                         b.OrganizationId == g.OrganizationId &&
                         b.IsActive) &&
                     db.SecurityAuditEvents.Any(a =>
                         a.ResourceId == g.Id &&
                         a.OrganizationId == g.OrganizationId &&
                         a.BranchId == g.BranchId &&
                         a.Action == "SyntheticStaffGrantProvisioned" &&
                         a.Outcome == AuditOutcome.Succeeded))
                ) &&
                g.IsActive &&
                g.CreatedBy == operatorReference &&
                g.EffectiveFromUtc <= verificationTime &&
                (g.EffectiveToUtc == null ||
                 g.EffectiveToUtc > verificationTime) &&
                db.Organizations.Any(o =>
                    o.Id == g.OrganizationId &&
                    o.IsActive));

        if (pendingGrant == null ||
            await db.LegacyIdentityMappings.AnyAsync(m =>
                m.IdentityUserId == pendingUser.Id))
        {
            throw new InvalidOperationException(
                "Synthetic administrator verification denied.");
        }

        // Simulate verified email state for synthetic qualification
        var confirmationToken =
            await userManager
                .GenerateEmailConfirmationTokenAsync(pendingUser);

        var confirmationResult =
            await userManager.ConfirmEmailAsync(
                pendingUser,
                confirmationToken);

        if (!confirmationResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Synthetic identity verification failed.");
        }

        var verificationCorrelationId =
            Guid.NewGuid().ToString("N");

        db.SecurityAuditEvents.Add(
            new SecurityAuditEvent
            {
                OccurredAtUtc = verificationTime,
                OrganizationId = pendingGrant.OrganizationId,
                BranchId = pendingGrant.BranchId,
                ResourceId = pendingUser.Id,
                ResourceType = "IdentityUser",
                Action = "SyntheticIdentityVerification",
                Outcome = AuditOutcome.Succeeded,
                CorrelationId = verificationCorrelationId
            });

        await db.SaveChangesAsync();
        await verificationTransaction.CommitAsync();

        Console.WriteLine(
            "Synthetic identity verification completed.");

        Console.WriteLine(
            $"Audit correlation: {verificationCorrelationId}");

        Console.WriteLine(
            "Secure enrollment is still required.");

        return;
    }

    Console.Write("Organization name: ");
    var organizationName =
        Console.ReadLine() ?? string.Empty;

    Console.Write("Administrator full name: ");
    var fullName =
        Console.ReadLine() ?? string.Empty;

    Console.Write("Synthetic administrator email: ");
    var email =
        Console.ReadLine()?.Trim() ?? string.Empty;

    // Synthetic accounts only during qualification
    if (!email.EndsWith(
            "@example.invalid",
            StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Only synthetic example.invalid accounts are permitted.");
    }

    var staffGrantService = scope.ServiceProvider
        .GetRequiredService<StaffGrantService>();

    var correlationId = Guid.NewGuid();

    var identityUserId =
        await staffGrantService
            .ProvisionOrganizationWithInitialAdminAsync(
                organizationName,
                fullName,
                email,
                operatorReference,
                correlationId,
                DateTimeOffset.UtcNow.AddDays(1));

    if (!identityUserId.HasValue)
    {
        throw new InvalidOperationException(
            "Organization provisioning could not be completed.");
    }

    Console.WriteLine(
        "Organization and pending administrator created successfully.");

    Console.WriteLine(
        $"Audit correlation: {correlationId:N}");

    Console.WriteLine(
        "Identity verification and website enrollment are required.");

    return;
}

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