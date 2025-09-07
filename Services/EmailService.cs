using Microsoft.Extensions.Logging;

namespace AuctionApi.Services;

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;

    public EmailService(ILogger<EmailService> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(string to, string subject, string body)
    {
        // Dummy implementation: log instead of sending
        _logger.LogInformation("📧 Email to: {to}, Subject: {subject}, Body: {body}", to, subject, body);
        return Task.CompletedTask;
    }
}
