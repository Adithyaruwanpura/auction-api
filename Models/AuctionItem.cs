using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Models;

public class AuctionItem
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Title { get; set; } = default!;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = default!;

    [Range(0, double.MaxValue)]
    public decimal StartingPrice { get; set; }

    [Range(0, double.MaxValue)]
    public decimal CurrentPrice { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    [Required]
    public string SellerId { get; set; } = default!;
    public ApplicationUser Seller { get; set; } = default!;

    public bool IsClosed { get; set; } = false;


    public bool IsPaid { get; set; } = false;  // ✅ new field to mark payment status

    public ICollection<Bid> Bids { get; set; } = new List<Bid>();

    [MaxLength(50)]
    public string Category { get; set; } = "General";

    [MaxLength(50)]
    public string SubCategory { get; set; } = "Other";


    // ✅ NEW: store image file path/URL
    public string? ImageUrl { get; set; }
    // concurrency token to avoid lost updates when multiple bidders race


    [Timestamp]
    public byte[]? RowVersion { get; set; }

    // winner info after auction closed
    public string? WinnerId { get; set; }
    public ApplicationUser? Winner { get; set; }

    // final winning amount (if any)
    public decimal? WinningBidAmount { get; set; }
}
