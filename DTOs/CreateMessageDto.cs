using System.ComponentModel.DataAnnotations;

namespace AuctionApi.DTOs
{
    public class CreateMessageDto
    {
        [Required]
        public string ReceiverId { get; set; } = string.Empty;

        [Required]
        [MaxLength(1000)]
        public string Content { get; set; } = string.Empty;
    }
}
