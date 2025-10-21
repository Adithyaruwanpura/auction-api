using System.ComponentModel.DataAnnotations;

namespace AuctionApi.DTOs
{
    public class ReviewDto
    {
        [Required]
        public string SellerId { get; set; } = string.Empty;

        [Range(1, 5)]
        public int Rating { get; set; }

        [MaxLength(1000)]
        public string? Comment { get; set; }
    }
}
