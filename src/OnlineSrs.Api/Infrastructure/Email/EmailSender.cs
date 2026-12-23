using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace OnlineSrs.Api.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>"Log" writes the message to the log. "Smtp" sends it (MailHog in Docker, port 1025).</summary>
    public string Provider { get; set; } = "Log";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool UseTls { get; set; }
    public string? User { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = "no-reply@srs.local";
    public string FromName { get; set; } = "Online Student Registration";
    public int TimeoutSeconds { get; set; } = 5;
}

public interface IEmailSender
{
    /// <summary>Sends a message. Throws when it cannot be sent. The caller records the failure and carries on (US-11).</summary>
    Task SendAsync(string toAddress, string subject, string body, CancellationToken ct);
}

public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string toAddress, string subject, string body, CancellationToken ct)
    {
        logger.LogInformation("Email to {To}. Subject: {Subject}. Body: {Body}", toAddress, subject, body);
        return Task.CompletedTask;
    }
}

public sealed class SmtpEmailSender(EmailOptions options) : IEmailSender
{
    public async Task SendAsync(string toAddress, string subject, string body, CancellationToken ct)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        message.To.Add(MailboxAddress.Parse(toAddress));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));

        using var client = new SmtpClient { Timeout = options.TimeoutSeconds * 1000 };
        await client.ConnectAsync(options.Host, options.Port,
            options.UseTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, timeout.Token);
        if (!string.IsNullOrEmpty(options.User))
        {
            await client.AuthenticateAsync(options.User, options.Password ?? "", timeout.Token);
        }

        await client.SendAsync(message, timeout.Token);
        await client.DisconnectAsync(true, timeout.Token);
    }
}
