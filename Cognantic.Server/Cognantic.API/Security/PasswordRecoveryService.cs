using System.Data;
using System.Security.Cryptography;
using System.Text;
using Cognantic.Domain.Entities;
using Cognantic.Infrastructure.Identity;
using Cognantic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.API.Security;

public class PasswordRecoveryService
{
    private readonly CognanticDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    private static readonly TimeSpan RecoveryLifetime =
        TimeSpan.FromMinutes(15);

    private const int MaximumAttempts = 5;

    public PasswordRecoveryService(
        CognanticDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<PasswordResetDelivery?> CreateChallengeAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var user =
            await _userManager.FindByEmailAsync(email.Trim());

        if (!IsEligible(user))
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;

        // Prevent multiple outstanding reset challenges
        var existingChallenge = await _context.RecoveryChallenges
            .AnyAsync(c =>
                c.IdentityUserId == user!.Id &&
                c.Purpose == RecoveryPurpose.PasswordReset &&
                c.ConsumedAtUtc == null &&
                c.RevokedAtUtc == null &&
                c.ExpiresAtUtc > now,
                cancellationToken);

        if (existingChallenge)
        {
            return null;
        }

        // Generate a framework-managed reset token
        var token =
            await _userManager.GeneratePasswordResetTokenAsync(user!);

        var challenge = new RecoveryChallenge
        {
            IdentityUserId = user!.Id,
            Purpose = RecoveryPurpose.PasswordReset,
            TokenDigest = ComputeDigest(token),
            IssuedAtUtc = now,
            ExpiresAtUtc = now.Add(RecoveryLifetime),
            AttemptLimit = MaximumAttempts,
            FailedAttempts = 0,
            IsActive = true,
            CreatedBy = "System_Recovery"
        };

        _context.RecoveryChallenges.Add(challenge);

        AddAudit(
            "PasswordResetRequested",
            AuditOutcome.Succeeded,
            challenge.Id);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new PasswordResetDelivery
        {
            ChallengeId = challenge.Id,
            Email = user.Email!,
            Token = token
        };
    }

    public async Task<bool> ResetPasswordAsync(
        Guid challengeId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var challenge = await _context.RecoveryChallenges
            .SingleOrDefaultAsync(
                c => c.Id == challengeId &&
                     c.Purpose == RecoveryPurpose.PasswordReset,
                cancellationToken);

        var now = DateTimeOffset.UtcNow;

        if (challenge == null ||
            !challenge.IsActive ||
            challenge.ConsumedAtUtc != null ||
            challenge.RevokedAtUtc != null ||
            challenge.ExpiresAtUtc <= now ||
            challenge.FailedAttempts >= challenge.AttemptLimit)
        {
            AddAudit(
                "PasswordResetDenied",
                AuditOutcome.Denied,
                challenge?.Id);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return false;
        }

        var user = await _userManager.FindByIdAsync(
            challenge.IdentityUserId.ToString());

        bool tokenValid =
            IsEligible(user) &&
            !string.IsNullOrWhiteSpace(token) &&
            token.Length <= 4096 &&
            CryptographicOperations.FixedTimeEquals(
                challenge.TokenDigest,
                ComputeDigest(token));

        if (tokenValid)
        {
            tokenValid = await _userManager.VerifyUserTokenAsync(
                user!,
                _userManager.Options.Tokens.PasswordResetTokenProvider,
                UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
                token);
        }

        bool passwordValid =
            !string.IsNullOrWhiteSpace(newPassword) &&
            newPassword.Length <= 1024;

        if (tokenValid && passwordValid)
        {
            foreach (var validator in _userManager.PasswordValidators)
            {
                var validation = await validator.ValidateAsync(
                    _userManager,
                    user!,
                    newPassword);

                if (!validation.Succeeded)
                {
                    passwordValid = false;
                    break;
                }
            }
        }

        if (!tokenValid || !passwordValid)
        {
            challenge.FailedAttempts++;

            if (challenge.FailedAttempts >= challenge.AttemptLimit)
            {
                challenge.IsActive = false;
                challenge.RevokedAtUtc = now;
            }

            AddAudit(
                "PasswordResetDenied",
                AuditOutcome.Denied,
                challenge.Id);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return false;
        }

        // Reset password through ASP.NET Core Identity
        var result = await _userManager.ResetPasswordAsync(
            user!,
            token,
            newPassword);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();
            return false;
        }

        // Consume the challenge to prevent replay
        challenge.ConsumedAtUtc = now;
        challenge.IsActive = false;

        // Revoke existing authentication sessions
        var sessions = await _context.AuthSessions
            .Where(s =>
                s.IdentityUserId == user!.Id &&
                s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.IsActive = false;
            session.RevokedAtUtc = now;
        }

        // Revoke other outstanding recovery challenges
        var otherChallenges = await _context.RecoveryChallenges
            .Where(c =>
                c.IdentityUserId == user!.Id &&
                c.Id != challenge.Id &&
                c.ConsumedAtUtc == null &&
                c.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var other in otherChallenges)
        {
            other.IsActive = false;
            other.RevokedAtUtc = now;
        }

        AddAudit(
            "PasswordResetCompleted",
            AuditOutcome.Succeeded,
            challenge.Id,
            user!.Id);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task RevokeUndeliveredChallengeAsync(
     Guid challengeId,
     CancellationToken cancellationToken = default)
    {
        var challenge = await _context.RecoveryChallenges
            .SingleOrDefaultAsync(
                c => c.Id == challengeId &&
                     (c.Purpose == RecoveryPurpose.PasswordReset ||
                      c.Purpose == RecoveryPurpose.AccountEnrollment ||
                      c.Purpose == RecoveryPurpose.LegacyActivation) &&
                     c.ConsumedAtUtc == null &&
                     c.RevokedAtUtc == null,
                cancellationToken);

        if (challenge == null)
            return;

        challenge.IsActive = false;
        challenge.RevokedAtUtc = DateTimeOffset.UtcNow;

        var action =
            challenge.Purpose == RecoveryPurpose.PasswordReset
                ? "PasswordResetDeliveryFailed"
                : "EnrollmentDeliveryFailed";

        AddAudit(
            action,
            AuditOutcome.Failed,
            challenge.Id);

        await _context.SaveChangesAsync(cancellationToken);
    }
    // Issue and deliver an enrollment challenge
    internal async Task<bool> IssueEnrollmentChallengeAsync(
        Guid identityUserId,
        RecoveryPurpose purpose,
        Guid? legacyIdentityMappingId,
        IRecoveryTokenDelivery recoveryDelivery,
        CancellationToken cancellationToken = default)
    {
        if (!recoveryDelivery.IsAvailable)
            return false;

        var delivery = await CreateEnrollmentChallengeAsync(
            identityUserId,
            purpose,
            legacyIdentityMappingId,
            cancellationToken);

        if (delivery == null)
            return false;

        bool delivered;

        try
        {
            delivered = await recoveryDelivery.DeliverAsync(
                delivery,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            await RevokeUndeliveredChallengeAsync(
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
            await RevokeUndeliveredChallengeAsync(
                delivery.ChallengeId,
                CancellationToken.None);
        }

        return delivered;
    }
    // Issue an enrollment challenge for a previously authorized account
    internal async Task<PasswordResetDelivery?> CreateEnrollmentChallengeAsync(
        Guid identityUserId,
        RecoveryPurpose purpose,
        Guid? legacyIdentityMappingId,
        CancellationToken cancellationToken = default)
    {
        if (purpose != RecoveryPurpose.AccountEnrollment &&
            purpose != RecoveryPurpose.LegacyActivation)
        {
            return null;
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var user = await _userManager.FindByIdAsync(
            identityUserId.ToString());

        if (user == null ||
            !user.IsActive ||
            !user.RequiresEnrollment ||
            !user.EmailConfirmed ||
            !user.LockoutEnabled ||
            user.TwoFactorEnabled ||
            user.PasswordHash != null ||
            string.IsNullOrWhiteSpace(user.Email))
        {
            return null;
        }

        // Verify the previously approved legacy mapping
        if (purpose == RecoveryPurpose.LegacyActivation)
        {
            var mappingVerified =
                await _context.LegacyIdentityMappings.AnyAsync(
                    m => m.Id == legacyIdentityMappingId &&
                         m.IdentityUserId == user.Id &&
                         m.Status == LegacyIdentityStatus.Verified &&
                         m.VerifiedAtUtc != null &&
                         m.IsActive,
                    cancellationToken);

            if (!mappingVerified)
                return null;
        }
        else
        {
            if (legacyIdentityMappingId.HasValue ||
                await _context.LegacyIdentityMappings.AnyAsync(
                    m => m.IdentityUserId == user.Id,
                    cancellationToken))
            {
                return null;
            }
        }

        var now = DateTimeOffset.UtcNow;

        // Prevent multiple active enrollment challenges
        var existingChallenge =
            await _context.RecoveryChallenges.AnyAsync(
                c => c.IdentityUserId == user.Id &&
                     (c.Purpose == RecoveryPurpose.AccountEnrollment ||
                      c.Purpose == RecoveryPurpose.LegacyActivation) &&
                     c.IsActive &&
                     c.ConsumedAtUtc == null &&
                     c.RevokedAtUtc == null &&
                     c.ExpiresAtUtc > now,
                cancellationToken);

        if (existingChallenge)
            return null;

        var tokenPurpose =
            purpose == RecoveryPurpose.LegacyActivation
                ? "Cognantic.LegacyActivation"
                : "Cognantic.AccountEnrollment";

        var token = await _userManager.GenerateUserTokenAsync(
            user,
            _userManager.Options.Tokens.PasswordResetTokenProvider,
            tokenPurpose);

        var challenge = new RecoveryChallenge
        {
            IdentityUserId = user.Id,
            LegacyIdentityMappingId = legacyIdentityMappingId,
            Purpose = purpose,
            TokenDigest = ComputeDigest(token),
            IssuedAtUtc = now,
            ExpiresAtUtc = now.Add(RecoveryLifetime),
            AttemptLimit = MaximumAttempts,
            FailedAttempts = 0,
            IsActive = true,
            CreatedBy = "System_Enrollment"
        };

        _context.RecoveryChallenges.Add(challenge);

        AddAudit(
            "EnrollmentChallengeCreated",
            AuditOutcome.Succeeded,
            challenge.Id);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new PasswordResetDelivery
        {
            ChallengeId = challenge.Id,
            Email = user.Email,
            Token = token
        };
    }
    // Complete a pre-authorized account enrollment or legacy activation
    public async Task<bool> CompleteEnrollmentAsync(
        Guid challengeId,
        string token,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var challenge = await _context.RecoveryChallenges
            .SingleOrDefaultAsync(
                c => c.Id == challengeId &&
                     (c.Purpose == RecoveryPurpose.AccountEnrollment ||
                      c.Purpose == RecoveryPurpose.LegacyActivation),
                cancellationToken);

        var now = DateTimeOffset.UtcNow;

        if (challenge == null ||
            !challenge.IsActive ||
            challenge.ConsumedAtUtc != null ||
            challenge.RevokedAtUtc != null ||
            challenge.IssuedAtUtc > now ||
            challenge.ExpiresAtUtc <= now ||
            challenge.FailedAttempts >= challenge.AttemptLimit)
        {
            AddAudit(
                "EnrollmentDenied",
                AuditOutcome.Denied,
                challenge?.Id);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return false;
        }

        var user = await _userManager.FindByIdAsync(
            challenge.IdentityUserId.ToString());

        // Only previously authorized, verified pending accounts
        bool eligible =
            user != null &&
            user.IsActive &&
            user.RequiresEnrollment &&
            user.EmailConfirmed &&
            user.LockoutEnabled &&
            !user.TwoFactorEnabled &&
            user.PasswordHash == null;

        if (eligible)
        {
            if (challenge.Purpose == RecoveryPurpose.LegacyActivation)
            {
                // Require an already verified legacy identity mapping
                eligible = await _context.LegacyIdentityMappings
                    .AnyAsync(
                        m => m.Id == challenge.LegacyIdentityMappingId &&
                             m.IdentityUserId == user!.Id &&
                             m.Status == LegacyIdentityStatus.Verified &&
                             m.VerifiedAtUtc != null &&
                             m.IsActive,
                        cancellationToken);
            }
            else
            {
                // New enrollment must not bypass legacy verification
                eligible =
                    challenge.LegacyIdentityMappingId == null &&
                    !await _context.LegacyIdentityMappings.AnyAsync(
                        m => m.IdentityUserId == user!.Id,
                        cancellationToken);
            }
        }

        var tokenPurpose =
            challenge.Purpose == RecoveryPurpose.LegacyActivation
                ? "Cognantic.LegacyActivation"
                : "Cognantic.AccountEnrollment";

        bool tokenValid =
            eligible &&
            !string.IsNullOrWhiteSpace(token) &&
            token.Length <= 4096 &&
            CryptographicOperations.FixedTimeEquals(
                challenge.TokenDigest,
                ComputeDigest(token));

        if (tokenValid)
        {
            tokenValid = await _userManager.VerifyUserTokenAsync(
                user!,
                _userManager.Options.Tokens.PasswordResetTokenProvider,
                tokenPurpose,
                token);
        }

        bool passwordValid =
            !string.IsNullOrWhiteSpace(newPassword) &&
            newPassword.Length <= 1024;

        if (tokenValid && passwordValid)
        {
            foreach (var validator in _userManager.PasswordValidators)
            {
                var validation = await validator.ValidateAsync(
                    _userManager,
                    user!,
                    newPassword);

                if (!validation.Succeeded)
                {
                    passwordValid = false;
                    break;
                }
            }
        }

        if (!tokenValid || !passwordValid)
        {
            challenge.FailedAttempts++;

            if (challenge.FailedAttempts >= challenge.AttemptLimit)
            {
                challenge.IsActive = false;
                challenge.RevokedAtUtc = now;
            }

            AddAudit(
                "EnrollmentDenied",
                AuditOutcome.Denied,
                challenge.Id);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return false;
        }

        // Establish the first framework-managed password
        user!.RequiresEnrollment = false;

        var result = await _userManager.AddPasswordAsync(
            user,
            newPassword);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            _context.ChangeTracker.Clear();

            return false;
        }

        // Consume the enrollment challenge
        challenge.ConsumedAtUtc = now;
        challenge.IsActive = false;

        // Revoke any previous sessions
        var sessions = await _context.AuthSessions
            .Where(s =>
                s.IdentityUserId == user.Id &&
                s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.IsActive = false;
            session.RevokedAtUtc = now;
        }

        // Revoke other outstanding recovery challenges
        var otherChallenges = await _context.RecoveryChallenges
            .Where(c =>
                c.IdentityUserId == user.Id &&
                c.Id != challenge.Id &&
                c.ConsumedAtUtc == null &&
                c.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var other in otherChallenges)
        {
            other.IsActive = false;
            other.RevokedAtUtc = now;
        }

        AddAudit(
            "EnrollmentCompleted",
            AuditOutcome.Succeeded,
            challenge.Id,
            user.Id);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }
    private static bool IsEligible(ApplicationUser? user)
    {
        return user != null &&
               user.IsActive &&
               !user.RequiresEnrollment &&
               user.EmailConfirmed &&
               user.LockoutEnabled &&
               !user.TwoFactorEnabled;
    }

    private static byte[] ComputeDigest(string token)
    {
        return SHA256.HashData(
            Encoding.UTF8.GetBytes(token));
    }

    private void AddAudit(
        string action,
        AuditOutcome outcome,
        Guid? resourceId,
        Guid? actorId = null)
    {
        _context.SecurityAuditEvents.Add(
            new SecurityAuditEvent
            {
                OccurredAtUtc = DateTimeOffset.UtcNow,
                ActorIdentityUserId = actorId,
                ResourceId = resourceId,
                Action = action,
                ResourceType = "RecoveryChallenge",
                Outcome = outcome,
                CorrelationId = Guid.NewGuid().ToString("N")
            });
    }
}

// Internal delivery data — never return through an API response
// or include in application logs.
public class PasswordResetDelivery
{
    public Guid ChallengeId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Token { get; init; } = string.Empty;
}