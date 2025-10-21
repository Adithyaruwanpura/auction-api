using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AuctionApi.Models
{
    public class Review
    {
        public int Id { get; set; }

        [Required]
        public string ReviewerId { get; set; } = string.Empty; // bidder

        [Required]
        public string SellerId { get; set; } = string.Empty;   // seller being rated

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(1000)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("ReviewerId")]
        public ApplicationUser? Reviewer { get; set; }

        [ForeignKey("SellerId")]
        public ApplicationUser? Seller { get; set; }
    }
}
