using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AuctionApi.Models
{
    public enum ShippingStatus
    {
        Pending,       // Waiting to ship
        Shipped,       // Seller dispatched
        InTransit,     // Courier delivering
        Delivered,     // Buyer received
        Cancelled      // Cancelled or returned
    }

    public class Shipping
    {
        public int Id { get; set; }

        [Required]
        public int TransactionId { get; set; }
        public Transaction Transaction { get; set; } = default!;

        [Required]
        [StringLength(255)]
        public string ReceiverName { get; set; } = default!;

        [Required]
        [StringLength(500)]
        public string Address { get; set; } = default!;

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(20)]
        public string? PostalCode { get; set; }

        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(100)]
        public string? Courier { get; set; }

        [StringLength(100)]
        public string? TrackingNumber { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ShippingStatus Status { get; set; } = ShippingStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
