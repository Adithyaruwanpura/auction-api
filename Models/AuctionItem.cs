using AuctionApi.Models;

public class AuctionItem
{
    public int Id { get; set; }
    public string Title { get; set; } = default!;
    public string Description { get; set; } = default!;
    public decimal StartingPrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string SellerId { get; set; } = default!;
    public ApplicationUser Seller { get; set; } = default!;
    public bool IsClosed { get; set; } = false;
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
}
