
using System.ComponentModel.DataAnnotations;

namespace AuctionApi.DTOs;


// switched from positional record to class to allow validation attributes
public class CreateAuctionRequest
{
    [Required, MaxLength(120)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue)]
    public decimal StartingPrice { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    [Required, MaxLength(50)]
    public string Category { get; set; } = "General";

    [Required, MaxLength(50)]
    public string SubCategory { get; set; } = "Other";

    public IFormFile? Image { get; set; }
}


public record UpdateAuctionRequest(
    [StringLength(120)] string? Title,
    [StringLength(2000)] string? Description,
    DateTime? EndTime);

public record AuctionItemDto(
    int Id, string Title, string Description, decimal CurrentPrice,
    DateTime StartTime, DateTime EndTime,
    string SellerId, string SellerName, bool IsClosed , int BidCount , string Category, string SubCategory, string? ImageUrl );
