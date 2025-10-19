using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AuctionApi.Services
{
    public class EmailService : IEmailService
    {
        private readonly ILogger<EmailService> _logger;
        private readonly IConfiguration _config;

        public EmailService(ILogger<EmailService> logger, IConfiguration config)
        {
            _logger = logger;
            _config = config;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            try
            {
                var host = _config["Email:SmtpHost"];
                var port = int.Parse(_config["Email:SmtpPort"] ?? "587");
                var user = _config["Email:SmtpUser"];
                var pass = _config["Email:SmtpPass"];
                var fromEmail = _config["Email:FromEmail"];
                var fromName = _config["Email:FromName"];

                using var client = new SmtpClient(host, port)
                {
                    Credentials = new NetworkCredential(user, pass),
                    EnableSsl = true
                };

                var mail = new MailMessage()
                {
                    From = new MailAddress(fromEmail ?? "no-reply@auction.local", fromName ?? "Auction System"),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };

                mail.To.Add(to);

                await client.SendMailAsync(mail);

                _logger.LogInformation("✅ Email sent to {To} | Subject: {Subject}", to, subject);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to send email to {To}", to);
            }
        }
    }
}
