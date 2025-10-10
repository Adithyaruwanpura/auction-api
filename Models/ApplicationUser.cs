using Microsoft.AspNetCore.Identity;

namespace AuctionApi.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = default!;

    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? Bio { get; set; }
}
