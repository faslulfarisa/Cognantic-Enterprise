namespace Cognantic.API.Security;

public interface IRecoveryTokenDelivery
{
    bool IsAvailable { get; }

    Task<bool> DeliverAsync(
        PasswordResetDelivery delivery,
        CancellationToken cancellationToken = default);
}

// External recovery delivery remains disabled by default.
public class DisabledRecoveryTokenDelivery
    : IRecoveryTokenDelivery
{
    public bool IsAvailable => false;

    public Task<bool> DeliverAsync(
        PasswordResetDelivery delivery,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }
}