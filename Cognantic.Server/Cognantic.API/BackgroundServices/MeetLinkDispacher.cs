using Cognantic.Application.Common.Interfaces;
using MailKit.Net.Smtp;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using System.Net.Mail;

namespace Cognantic.API.BackgroundServices;

public class MeetLinkDispatcher : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MeetLinkDispatcher> _logger;
    private readonly IConfiguration _config;
    private const int NotifyWindowMin = 13;
    private const int NotifyWindowMax = 17;

    public MeetLinkDispatcher(IServiceScopeFactory scopeFactory, ILogger<MeetLinkDispatcher> logger, IConfiguration config)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPendingLinksAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "MeetLinkDispatcher error");
            }
            await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
        }
    }

    private async Task DispatchPendingLinksAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ICognanticDbContext>();
        var now = DateTime.UtcNow;
        var minTime = now.AddMinutes(NotifyWindowMin);
        var maxTime = now.AddMinutes(NotifyWindowMax);

        var sessions = await db.Session
            .Include(s => s.Clinician)
            .Include(s => s.Patient).ThenInclude(p => p.User)
            .Where(s => s.Status == "Scheduled" && s.IsActive &&
                        s.MeetLink != null && s.LinkSentAt == null &&
                        s.SessionDate >= minTime && s.SessionDate <= maxTime)
            .ToListAsync(ct);

        foreach (var session in sessions)
        {
            try
            {
                var patientEmail = session.Patient.User.Email;
                var patientName = session.Patient.User.FullName;
                var clinicianEmail = session.Clinician.Email;
                var clinicianName = session.Clinician.Name;
                var meetLink = session.MeetLink!;

                // Send to patient
                if (!string.IsNullOrWhiteSpace(patientEmail))
                    await SendEmailAsync(patientEmail, patientName,
                        "Your session starts in 15 minutes — join link inside",
                        BuildEmailBody(patientName, clinicianName, session.SessionDate, meetLink, true));

                // Send to clinician
                if (!string.IsNullOrWhiteSpace(clinicianEmail))
                    await SendEmailAsync(clinicianEmail, clinicianName,
                        $"Session with {patientName} starts in 15 minutes",
                        BuildEmailBody(clinicianName, patientName, session.SessionDate, meetLink, false));

                session.LinkSentAt = now;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send meet link for session {SessionId}", session.SessionId);
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private static string BuildEmailBody(string recipientName, string otherPartyName, DateTime sessionTime, string meetLink, bool isPatient)
    {
        var role = isPatient ? "clinician" : "patient";
        return $"""
            <!DOCTYPE html>
            <html>
            <body>
              <h2>Cognantic — Session Reminder</h2>
              <p>Hi <strong>{recipientName}</strong>,</p>
              <p>Your session with your {role} <strong>{otherPartyName}</strong> starts in <strong>15 minutes</strong>.</p>
              <p><strong>Time:</strong> {sessionTime:f} (UTC)</p>
              <div style="margin:24px 0;">
                <a href="{meetLink}" style="background:#39786A; color:white; padding:10px 20px; text-decoration:none;">Join Session</a>
              </div>
              <p>Or copy this link: <a href="{meetLink}">{meetLink}</a></p>
              <hr/>
              <p style="color:#aaa;">Automated reminder from Cognantic.</p>
            </body>
            </html>
            """;
    }

    private async Task SendEmailAsync(string to, string name, string subject, string body)
    {
        var smtpHost = _config["Email:SmtpHost"] ?? "smtp.gmail.com";
        var smtpPort = int.Parse(_config["Email:SmtpPort"] ?? "587");
        var smtpUser = _config["Email:Username"] ?? throw new Exception("Email:Username missing");
        var smtpPass = _config["Email:Password"] ?? throw new Exception("Email:Password missing");
        var fromAddr = _config["Email:FromAddress"] ?? smtpUser;
        var fromName = _config["Email:FromName"] ?? "Cognantic";

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromAddr));
        message.To.Add(new MailboxAddress(name, to));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = body };

        using var client = new MailKit.Net.Smtp.SmtpClient();
        await client.ConnectAsync(smtpHost, smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(smtpUser, smtpPass);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}