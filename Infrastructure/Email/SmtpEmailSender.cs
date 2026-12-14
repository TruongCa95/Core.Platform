using System.Net;
using System.Net.Mail;
using BuildingBlocks.Notifications;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Email
{
    /// <summary>
    /// Sends mail through SMTP. It is off until "Email:Enabled" is true in configuration, and a failed
    /// delivery is logged instead of thrown so a mail problem never breaks the action that triggered it.
    /// </summary>
    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly IConfiguration _config;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task SendAsync(string to, string subject, string body, bool isHtml = false, CancellationToken cancellationToken = default)
        {
            var section = _config.GetSection("Email");
            if (!section.GetValue<bool>("Enabled") || string.IsNullOrWhiteSpace(to)) return;

            try
            {
                var host = section["Host"];
                var from = section["From"];
                if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
                {
                    _logger.LogWarning("Email is enabled but Email:Host / Email:From are not configured; skipping mail to {To}.", to);
                    return;
                }

                using var client = new SmtpClient(host, section.GetValue("Port", 587))
                {
                    EnableSsl = section.GetValue("EnableSsl", true),
                };
                var user = section["User"];
                if (!string.IsNullOrWhiteSpace(user))
                {
                    client.Credentials = new NetworkCredential(user, section["Password"]);
                }

                using var message = new MailMessage(from, to, subject, body) { IsBodyHtml = isHtml };
                await client.SendMailAsync(message, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not send email to {To}.", to);
            }
        }
    }
}
