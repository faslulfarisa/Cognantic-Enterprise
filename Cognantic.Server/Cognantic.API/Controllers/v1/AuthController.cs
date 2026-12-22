using System.ComponentModel.DataAnnotations;
using Cognantic.API.Security;
using Cognantic.Infrastructure.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace ProjectCognantic.API.Controllers.v1;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuthController : ControllerBase
{
    private readonly IdentitySessionService _sessionService;
    private readonly IAntiforgery _antiforgery;
    private readonly UserManager<ApplicationUser> _userManager;

    // Password recovery dependencies
    private readonly PasswordRecoveryService _recoveryService;
    private readonly IRecoveryTokenDelivery _recoveryDelivery;

    public AuthController(
    IdentitySessionService sessionService,
    IAntiforgery antiforgery,
    UserManager<ApplicationUser> userManager,
    PasswordRecoveryService recoveryService,
    IRecoveryTokenDelivery recoveryDelivery)
    {
        _sessionService = sessionService;
        _antiforgery = antiforgery;
        _userManager = userManager;
        _recoveryService = recoveryService;
        _recoveryDelivery = recoveryDelivery;
    }

    // Issue anti-forgery token for the first-party client
    [HttpGet("csrf")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRequests")]
    public IActionResult GetCsrfToken()
    {
        var tokens =
            _antiforgery.GetAndStoreTokens(HttpContext);

        return Ok(new
        {
            requestToken = tokens.RequestToken
        });
    }

    // Authenticate using ASP.NET Core Identity
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRequests")]
    public async Task<IActionResult> Login(
        [FromBody] IdentityLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return Conflict(new
            {
                message = "Sign out before signing in again."
            });
        }

        var success = await _sessionService.LoginAsync(
            request.Email,
            request.Password,
            HttpContext,
            cancellationToken);

        if (!success)
        {
            return Unauthorized(new
            {
                message = "Invalid credentials."
            });
        }

        return NoContent();
    }

    // Return the authenticated user's identity and current grants
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(
        [FromServices] StaffGrantService staffGrantService,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null ||
            !user.IsActive ||
            user.RequiresEnrollment ||
            !user.EmailConfirmed)
        {
            return Unauthorized();
        }

        var grants = await staffGrantService
            .GetCurrentGrants(User)
            .Select(g => new
            {
                organizationId = g.OrganizationId,
                branchId = g.BranchId,
                role = g.Role
            })
            .Distinct()
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            id = user.Id,
            name = user.FullName,
            email = user.Email,
            grants
        });
    }


    // Revoke the current session and clear its cookie
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        CancellationToken cancellationToken)
    {
        await _sessionService.LogoutAsync(
            HttpContext,
            cancellationToken);

        return NoContent();
    }

    // Request a secure password reset
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRequests")]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] IdentityForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!_recoveryDelivery.IsAvailable)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    message = "Password recovery is currently unavailable."
                });
        }

        var delivery = await _recoveryService.CreateChallengeAsync(
            request.Email,
            cancellationToken);

        if (delivery != null)
        {
            bool delivered;

            try
            {
                delivered = await _recoveryDelivery.DeliverAsync(
                    delivery,
                    cancellationToken);
            }
            catch (OperationCanceledException)
        when (cancellationToken.IsCancellationRequested)
            {
                await _recoveryService.RevokeUndeliveredChallengeAsync(
                    delivery.ChallengeId,
                    CancellationToken.None);

                throw;
            }
            catch (Exception)
            {
                delivered = false;
            }

            if (!delivered)
            {
                await _recoveryService.RevokeUndeliveredChallengeAsync(
                    delivery.ChallengeId,
                    CancellationToken.None);
            }
        }

        return Accepted(new
        {
            message = "If the account is eligible, recovery instructions will be sent."
        });
    }

    // Complete password reset using a verified challenge
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRequests")]
    public async Task<IActionResult> ResetPassword(
        [FromBody] IdentityResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var success = await _recoveryService.ResetPasswordAsync(
            request.ChallengeId,
            request.Token,
            request.NewPassword,
            cancellationToken);

        if (!success)
        {
            return BadRequest(new
            {
                message = "Password reset could not be completed."
            });
        }

        return NoContent();
    }
    // Complete controlled account enrollment
    [HttpPost("complete-enrollment")]
    [AllowAnonymous]
    [EnableRateLimiting("AuthRequests")]
    public async Task<IActionResult> CompleteEnrollment(
        [FromBody] IdentityResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var success = await _recoveryService.CompleteEnrollmentAsync(
            request.ChallengeId,
            request.Token,
            request.NewPassword,
            cancellationToken);

        if (!success)
        {
            return BadRequest(new
            {
                message = "Account enrollment could not be completed."
            });
        }

        return NoContent();
    }
}

public class IdentityLoginRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(1024)]
    public string Password { get; set; } = string.Empty;
}

public class IdentityForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;
}

public class IdentityResetPasswordRequest
{
    public Guid ChallengeId { get; set; }

    [Required]
    [StringLength(4096)]
    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(1024)]
    public string NewPassword { get; set; } = string.Empty;
}