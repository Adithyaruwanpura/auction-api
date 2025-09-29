using AuctionApi.Models;

namespace AuctionApi.Services;

public interface IAuctionService
{
    Task<AuctionItem> CreateAuctionAsync(string sellerId, string title, string description, decimal startingPrice, DateTime start, DateTime end, string category, string subCategory, CancellationToken ct = default);
    Task<(bool ok, string? error)> PlaceBidAsync(int auctionId, string bidderId, decimal amount, CancellationToken ct = default);
}
