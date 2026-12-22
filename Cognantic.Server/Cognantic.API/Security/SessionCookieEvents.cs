using Cognantic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Cognantic.API.Security;

public class SessionCookieEvents : CookieAuthenticationEvents
{
    public const string SessionIdClaim = "cognantic_session_id";

    public static readonly TimeSpan SessionLifetime =
        TimeSpan.FromMinutes(30);

    private readonly CognanticDbContext _context;
    private readonly IdentityOptions _identityOptions;

    public SessionCookieEvents(
        CognanticDbContext context,
        IOptions<IdentityOptions> identityOptions)
    {
        _context = context;
        _identityOptions = identityOptions.Value;
    }

    public override async Task ValidatePrincipal(
        CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;

        var userIdValue = principal?
            .FindFirst(_identityOptions.ClaimsIdentity.UserIdClaimType)?
            .Value;

        var sessionIdValue = principal?
            .FindFirst(SessionIdClaim)?
            .Value;

        var securityStamp = principal?
            .FindFirst(_identityOptions.ClaimsIdentity.SecurityStampClaimType)?
            .Value;

        if (!Guid.TryParse(userIdValue, out var userId) ||
            !Guid.TryParse(sessionIdValue, out var sessionId) ||
            string.IsNullOrWhiteSpace(securityStamp))
        {
            await RejectSessionAsync(context);
            return;
        }

        var now = DateTimeOffset.UtcNow;

        var session = await (
            from s in _context.AuthSessions.AsNoTracking()
            join u in _context.Users.AsNoTracking()
                on s.IdentityUserId equals u.Id
            where s.Id == sessionId
                && s.IdentityUserId == userId
                && s.IsActive
                && s.RevokedAtUtc == null
                && s.IssuedAtUtc <= now
                && s.ExpiresAtUtc > now
                && u.IsActive
                && !u.RequiresEnrollment
                && u.EmailConfirmed
            select new
            {
                u.SecurityStamp
            })
            .SingleOrDefaultAsync(
                context.HttpContext.RequestAborted);

        if (session == null ||
            !string.Equals(
                session.SecurityStamp,
                securityStamp,
                StringComparison.Ordinal))
        {
            await RejectSessionAsync(context);
            return;
        }

        context.ShouldRenew = false;
    }

    private static async Task RejectSessionAsync(
        CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();

        await context.HttpContext.SignOutAsync(
            IdentityConstants.ApplicationScheme);
    }

    public override Task RedirectToLogin(
        RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode =
            StatusCodes.Status401Unauthorized;

        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(
        RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode =
            StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    }
}