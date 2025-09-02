using Microsoft.AspNetCore.Identity;

namespace AuctionApi.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = default!;
}
