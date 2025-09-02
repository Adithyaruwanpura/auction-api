using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Models;

public class Bid
{
    public int Id { get; set; }

    public int AuctionItemId { get; set; }
    public AuctionItem AuctionItem { get; set; } = default!;

    [Required]
    public string BidderId { get; set; } = default!;
    public ApplicationUser Bidder { get; set; } = default!;

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    public DateTime Time { get; set; } = DateTime.UtcNow;
}
