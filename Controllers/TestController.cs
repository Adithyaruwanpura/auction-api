using AuctionApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    private readonly IEmailService _email;

    public TestController(IEmailService email)
    {
        _email = email;
    }

    [HttpGet("send")]
    public async Task<IActionResult> SendTestEmail()
    {
        await _email.SendEmailAsync("test@example.com", "✅ Mailtrap Test", "<h3>Hello from Auction System!</h3><p>This is a test email.</p>");
        return Ok("Test email sent. Check Mailtrap inbox.");
    }
}
