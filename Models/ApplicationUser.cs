using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = default!;

    [StringLength(255)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(100)]
    public string? Country { get; set; }

    [StringLength(20)]
    public string? PostalCode { get; set; }   

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(300)]
    public string? Bio { get; set; }
}
