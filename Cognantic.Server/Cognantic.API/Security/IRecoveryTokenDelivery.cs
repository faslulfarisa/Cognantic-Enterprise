using System.Data.Common;
using System.Diagnostics;
using Microsoft.Extensions.Hosting;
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
// Local delivery for isolated P01 synthetic qualification only.
internal sealed class SyntheticClipboardRecoveryTokenDelivery
    : IRecoveryTokenDelivery
{
   private readonly IHostEnvironment _environment;
private readonly DbConnection _connection;
private readonly bool _legacyPatientActivation;
private readonly bool _qualificationPatientEnrollment;
private readonly bool _qualificationPatientPasswordReset;

public SyntheticClipboardRecoveryTokenDelivery(
    IHostEnvironment environment,
    DbConnection connection,
    bool legacyPatientActivation = false,
    bool qualificationPatientEnrollment = false,
    bool qualificationPatientPasswordReset = false)
{
    _environment = environment;
    _connection = connection;
    _legacyPatientActivation = legacyPatientActivation;
    _qualificationPatientEnrollment =
        qualificationPatientEnrollment;
    _qualificationPatientPasswordReset =
        qualificationPatientPasswordReset;
}

public bool IsAvailable =>
    _environment.IsDevelopment() &&
    OperatingSystem.IsWindows() &&
    !Console.IsInputRedirected &&
    !Console.IsOutputRedirected &&
    !(_legacyPatientActivation &&
      (_qualificationPatientEnrollment ||
       _qualificationPatientPasswordReset)) &&
    !(_qualificationPatientEnrollment &&
      _qualificationPatientPasswordReset) &&
    string.Equals(
        _connection.DataSource,
        @".\SQLEXPRESS",
        StringComparison.OrdinalIgnoreCase) &&
    string.Equals(
        _connection.Database,
        _legacyPatientActivation ||
        _qualificationPatientEnrollment ||
        _qualificationPatientPasswordReset
            ? "CognanticP01_Upgrade"
            : "CognanticP01_Clean",
        StringComparison.OrdinalIgnoreCase);

public async Task<bool> DeliverAsync(
    PasswordResetDelivery delivery,
    CancellationToken cancellationToken = default)
{
    if (!IsAvailable ||
        !delivery.Email.EndsWith(
            "@example.invalid",
            StringComparison.OrdinalIgnoreCase) ||
        (_legacyPatientActivation &&
         !string.Equals(
             delivery.Email,
             "patient.p01@example.invalid",
             StringComparison.OrdinalIgnoreCase)) ||
        ((_qualificationPatientEnrollment ||
          _qualificationPatientPasswordReset) &&
         !string.Equals(
             delivery.Email,
             "patient2.p01@example.invalid",
             StringComparison.OrdinalIgnoreCase)) ||
        delivery.ChallengeId == Guid.Empty ||
        string.IsNullOrWhiteSpace(delivery.Token))
    {
        return false;
    }

    // Keep sensitive values in the URL fragment.
    var recoveryLink =
        (_qualificationPatientPasswordReset
            ? "https://localhost:5173/#auth=reset"
            : "https://localhost:5173/#auth=enrollment") +
        "&challengeId=" +
        Uri.EscapeDataString(
            delivery.ChallengeId.ToString("D")) +
        "&token=" +
        Uri.EscapeDataString(delivery.Token);

    try
    {
        if (!await CopyAsync(
                recoveryLink,
                cancellationToken))
        {
            return false;
        }

        Console.WriteLine(
            "Private synthetic recovery link copied.");

        Console.WriteLine(
            "Paste the link directly into your browser address bar.");

        Console.WriteLine(
            "Press Enter after the authorized form opens.");

        return Console.ReadLine() != null;
    }
    finally
    {
        if (!await CopyAsync(
                "Cognantic synthetic delivery finished.",
                CancellationToken.None))
        {
            throw new InvalidOperationException(
                "Clipboard cleanup failed.");
        }
    }
}
    private static async Task<bool> CopyAsync(
        string value,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(
                Environment.SystemDirectory,
                "WindowsPowerShell",
                "v1.0",
                "powershell.exe"),

            UseShellExecute = false,
            CreateNoWindow = true,

            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-NonInteractive");
        startInfo.ArgumentList.Add("-Command");

        startInfo.ArgumentList.Add(
            "Set-Clipboard -Value ([Console]::In.ReadToEnd()) -ErrorAction Stop");

        using var process = new Process
        {
            StartInfo = startInfo
        };

        if (!process.Start())
            return false;

        try
        {
            var output =
                process.StandardOutput.ReadToEndAsync();

            var errors =
                process.StandardError.ReadToEndAsync();

            await process.StandardInput.WriteAsync(value);
            process.StandardInput.Close();

            await process.WaitForExitAsync(
                cancellationToken);

            await Task.WhenAll(output, errors);

            return process.ExitCode == 0;
        }
        finally
        {
            if (!process.HasExited)
                process.Kill();
        }
    }
}