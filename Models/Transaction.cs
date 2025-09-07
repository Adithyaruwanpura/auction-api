using System.ComponentModel.DataAnnotations;

namespace AuctionApi.Models;

public enum TransactionStatus
{
    Pending,
    Completed,
    Failed
}

public class Transaction
{
    public int Id { get; set; }

    [Required]
    public int AuctionItemId { get; set; }
    public AuctionItem AuctionItem { get; set; } = default!;

    [Required]
    public string BuyerId { get; set; } = default!;
    public ApplicationUser Buyer { get; set; } = default!;

    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }

    public TransactionStatus Status { get; set; } = TransactionStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
