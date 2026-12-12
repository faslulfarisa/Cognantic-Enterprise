using Cognantic.Application.Common;
using Cognantic.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cognantic.Application.Features.Auth;

public class ForgotPasswordRequest : IRequest<Result<ForgotPasswordResponse>>
{
    public string Email { get; set; } = string.Empty;
}

public class ForgotPasswordResponse
{
    public string Message { get; set; } = string.Empty;
    // Token is intentionally NOT returned — it is sent by email only.
}

public class ForgotPasswordHandler
    : IRequestHandler<ForgotPasswordRequest, Result<ForgotPasswordResponse>>
{
    private readonly ICognanticDbContext _context;
    private readonly IEmailService _email;

    public ForgotPasswordHandler(ICognanticDbContext context, IEmailService email)
    {
        _context = context;
        _email = email;
    }

    public async Task<Result<ForgotPasswordResponse>> Handle(
        ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        // 1. Look up user — always reply success so attackers can't enumerate emails
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive, cancellationToken);

        if (user == null)
        {
            return Result<ForgotPasswordResponse>.Success(new ForgotPasswordResponse
            {
                Message = "If that email is registered, a reset code has been sent.",
            });
        }

        // 2. Generate 6-digit OTP, valid 15 minutes
        var otp = new Random().Next(100000, 999999).ToString();
        user.ResetToken = otp;
        user.ResetTokenExpiry = DateTime.UtcNow.AddMinutes(15);
        await _context.SaveChangesAsync(cancellationToken);

        // 3. Send email
        var displayName = !string.IsNullOrWhiteSpace(user.FullName)
            ? user.FullName
            : user.Email;

        var subject = "Cognantic — Your Password Reset Code";
        var html = BuildEmailHtml(displayName, otp);

        await _email.SendAsync(user.Email, displayName, subject, html);

        return Result<ForgotPasswordResponse>.Success(new ForgotPasswordResponse
        {
            Message = "A 6-digit reset code has been sent to your email.",
        });
    }

    // ── Branded HTML email template ───────────────────────────────
    private static string BuildEmailHtml(string name, string otp) => $"""
        <!DOCTYPE html>
        <html>
        <head>
          <meta charset="utf-8"/>
          <meta name="viewport" content="width=device-width,initial-scale=1"/>
        </head>
        <body style="margin:0;padding:0;background:#F7F6F2;font-family:'Segoe UI',sans-serif;">
          <table width="100%" cellpadding="0" cellspacing="0" style="background:#F7F6F2;padding:40px 0;">
            <tr>
              <td align="center">
                <table width="480" cellpadding="0" cellspacing="0"
                       style="background:white;border-radius:24px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,0.08);">

                  <!-- Header -->
                  <tr>
                    <td style="background:#39786A;padding:32px 40px;text-align:center;">
                      <p style="margin:0;color:white;font-size:22px;font-weight:800;letter-spacing:-0.02em;">
                        COGNANTIC
                      </p>
                      <p style="margin:6px 0 0;color:rgba(255,255,255,0.6);font-size:12px;letter-spacing:0.1em;text-transform:uppercase;">
                        Mental Wellness Platform
                      </p>
                    </td>
                  </tr>

                  <!-- Body -->
                  <tr>
                    <td style="padding:40px;">
                      <p style="margin:0 0 8px;font-size:24px;font-weight:700;color:#1C1C1E;">
                        Hello, {name}
                      </p>
                      <p style="margin:0 0 28px;font-size:14px;color:#64748B;line-height:1.6;">
                        We received a request to reset your Cognantic password.
                        Use the code below — it expires in <strong>15 minutes</strong>.
                      </p>

                      <!-- OTP Box -->
                      <div style="background:#F7F6F2;border:2px dashed #39786A;border-radius:16px;
                                  padding:28px;text-align:center;margin-bottom:28px;">
                        <p style="margin:0 0 8px;font-size:11px;font-weight:700;
                                  text-transform:uppercase;letter-spacing:0.2em;color:#94A3B8;">
                          Your Reset Code
                        </p>
                        <p style="margin:0;font-size:42px;font-weight:800;
                                  letter-spacing:0.25em;color:#39786A;">
                          {otp}
                        </p>
                      </div>

                      <p style="margin:0 0 24px;font-size:13px;color:#64748B;line-height:1.6;">
                        If you didn't request a password reset, you can safely ignore this email.
                        Your account remains secure.
                      </p>

                      <hr style="border:none;border-top:1px solid #F1F5F9;margin:0 0 24px;"/>
                      <p style="margin:0;font-size:12px;color:#94A3B8;text-align:center;">
                        © {DateTime.UtcNow.Year} Cognantic · Science-based mental healthcare
                      </p>
                    </td>
                  </tr>

                </table>
              </td>
            </tr>
          </table>
        </body>
        </html>
        """;
}