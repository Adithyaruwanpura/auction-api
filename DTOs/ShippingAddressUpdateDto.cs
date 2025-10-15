using AuctionApi.Models;
using System.Text.Json.Serialization;

namespace AuctionApi.DTOs
{
    public class ShippingUpdateDto
    {
        public string? Courier { get; set; }
        public string? TrackingNumber { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ShippingStatus? Status { get; set; }
    }

    public class ShippingAddressUpdateDto
    {
        public string Address { get; set; } = "";
        public string City { get; set; } = "";
        public string PostalCode { get; set; } = "";
        public string Phone { get; set; } = "";
    }
}
