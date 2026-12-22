using System.Security.Claims;
using Cognantic.Domain.Entities;
using Cognantic.Infrastructure.Identity;
using Cognantic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.API.Security;

public class IdentitySessionService
{
    private readonly CognanticDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public IdentitySessionService(
        CognanticDbContext context,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _context = context;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public async Task<bool> LoginAsync(
        string email,
        string password,
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        var user = await _userManager.FindByEmailAsync(email.Trim());

        if (user == null ||
            !user.IsActive ||
            user.RequiresEnrollment ||
            !user.EmailConfirmed ||
            !user.LockoutEnabled ||
            user.TwoFactorEnabled)
        {
            AddAudit(
                "LoginDenied",
                AuditOutcome.Denied);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return false;
        }

        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            AddAudit(
                "LoginDenied",
                AuditOutcome.Denied);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return false;
        }

        var now = DateTimeOffset.UtcNow;

        var session = new AuthSession
        {
            IdentityUserId = user.Id,
            IssuedAtUtc = now,
            ExpiresAtUtc = now.Add(
                SessionCookieEvents.SessionLifetime),
            IsActive = true,
            CreatedBy = "System_Identity"
        };

        var principal =
            await _signInManager.CreateUserPrincipalAsync(user);

        if (principal.Identity is not ClaimsIdentity identity)
        {
            throw new InvalidOperationException(
                "Identity principal could not be created.");
        }

        identity.AddClaim(new Claim(
            SessionCookieEvents.SessionIdClaim,
            session.Id.ToString()));

        _context.AuthSessions.Add(session);

        AddAudit(
            "SessionCreated",
            AuditOutcome.Succeeded,
            user.Id,
            session.Id);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await httpContext.SignInAsync(
            IdentityConstants.ApplicationScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                IssuedUtc = session.IssuedAtUtc,
                ExpiresUtc = session.ExpiresAtUtc,
                AllowRefresh = false
            });

        return true;
    }

    public async Task LogoutAsync(
        HttpContext httpContext,
        CancellationToken cancellationToken = default)
    {
        var userIdValue =
            _userManager.GetUserId(httpContext.User);

        var sessionIdValue = httpContext.User
            .FindFirst(SessionCookieEvents.SessionIdClaim)?
            .Value;

        if (Guid.TryParse(userIdValue, out var userId) &&
            Guid.TryParse(sessionIdValue, out var sessionId))
        {
            var session = await _context.AuthSessions
                .SingleOrDefaultAsync(
                    s => s.Id == sessionId &&
                         s.IdentityUserId == userId,
                    cancellationToken);

            if (session != null && session.RevokedAtUtc == null)
            {
                session.RevokedAtUtc = DateTimeOffset.UtcNow;
                session.IsActive = false;

                AddAudit(
                    "SessionRevoked",
                    AuditOutcome.Succeeded,
                    userId,
                    session.Id);

                await _context.SaveChangesAsync(
                    cancellationToken);
            }
        }

        await httpContext.SignOutAsync(
            IdentityConstants.ApplicationScheme);
    }

    private void AddAudit(
        string action,
        AuditOutcome outcome,
        Guid? actorId = null,
        Guid? resourceId = null)
    {
        _context.SecurityAuditEvents.Add(
            new SecurityAuditEvent
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                ActorIdentityUserId = actorId,
                ResourceId = resourceId,
                Action = action,
                ResourceType = "AuthSession",
                Outcome = outcome,
                CorrelationId = Guid.NewGuid().ToString("N")
            });
    }
}