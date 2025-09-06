
using System.ComponentModel.DataAnnotations;

namespace AuctionApi.DTOs;

public class PlaceBidRequest
{
    [Range(0.01, double.MaxValue)]
    public decimal Amount { get; set; }
}

