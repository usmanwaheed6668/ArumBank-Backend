using ArumBank.Application.Interfaces;
using ArumBank.Application.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ArumBank.Infrastructure.Services;

public sealed class MailKitEmailService(
    IOptions<EmailSettings> emailOptions,
    IHostEnvironment env,
    ILogger<MailKitEmailService> logger) : IEmailService
{
    private readonly EmailSettings _settings = emailOptions.Value;

    public async Task SendOtpEmailAsync(
        string toEmail, string recipientName, string otpCode, int lifetimeSeconds, CancellationToken ct = default)
    {
        // Development fallback when SMTP credentials are not configured
        if (string.IsNullOrWhiteSpace(_settings.Host))
        {
            if (!env.IsDevelopment())
                throw new InvalidOperationException("SMTP Host must be configured outside Development.");

            logger.LogWarning(
                "[DEV EMAIL FALLBACK] OTP for {Email} ({Name}): {OtpCode} (expires in {Seconds}s)",
                toEmail, recipientName, otpCode, lifetimeSeconds);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
        message.To.Add(new MailboxAddress(recipientName, toEmail));
        message.Subject = "ARUM Bank — Your Verification OTP Code";

        message.Body = new TextPart("html")
        {
            Text = $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;max-width:520px;margin:auto;padding:24px;border:1px solid #e2e8f0;border-radius:8px;">
                  <h2 style="color:#0f172a;margin-top:0;">ARUM Bank Verification</h2>
                  <p>Dear {System.Net.WebUtility.HtmlEncode(recipientName)},</p>
                  <p>Use the following One-Time Password (OTP) to complete your account verification:</p>
                  <div style="font-size:32px;font-weight:700;letter-spacing:6px;color:#0f766e;margin:20px 0;">{otpCode}</div>
                  <p style="color:#475569;font-size:14px;">This code expires in <strong>{lifetimeSeconds} seconds</strong>. Never share it with anyone.</p>
                </div>
                """
        };

        using var client = new SmtpClient();
        var secureSocket = _settings.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
        await client.ConnectAsync(_settings.Host, _settings.Port, secureSocket, ct);
        if (!string.IsNullOrWhiteSpace(_settings.Username))
            await client.AuthenticateAsync(_settings.Username, _settings.Password, ct);
        await client.SendAsync(message, cancellationToken: ct);
        await client.DisconnectAsync(true, ct);
    }
}
