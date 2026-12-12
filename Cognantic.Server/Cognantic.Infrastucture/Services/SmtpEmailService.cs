

using System.Net;
using System.Net.Mail;
using Cognantic.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Cognantic.Infrastructure.Services;

public class SmtpEmailService : IEmailService
{
    private readonly EmailSettings _settings;
    public SmtpEmailService(IOptions<EmailSettings> options)
    {
        _settings = options.Value;
    }

    public async Task SendAsync(
        string toEmail,
        string toName,
        string subject,
        string htmlBody)
    {
        using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
        {
            Credentials = new NetworkCredential(_settings.Username, _settings.Password),
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false
        };

        var from = new MailAddress(_settings.FromEmail, _settings.FromName);
        var to = new MailAddress(toEmail, toName);
        var message = new MailMessage(from, to)
        {
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
        };

        await client.SendMailAsync(message);
    }
}