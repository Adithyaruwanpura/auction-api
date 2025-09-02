using AuctionApi.Models;

public class Bid
{
    public int Id { get; set; }
    public int AuctionItemId { get; set; }
    public AuctionItem AuctionItem { get; set; } = default!;
    public string BidderId { get; set; } = default!;
    public ApplicationUser Bidder { get; set; } = default!;
    public decimal Amount { get; set; }
    public DateTime Time { get; set; } = DateTime.UtcNow;
}
