using AuctionApi.Models;
using AuctionApi.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Services;

public class AuctionService : IAuctionService
{
    private readonly IAuctionRepository _repo;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuctionService(IAuctionRepository repo, UserManager<ApplicationUser> userManager)
    {
        _repo = repo;
        _userManager = userManager;
    }

    public async Task<AuctionItem> CreateAuctionAsync(string sellerId, string title, string description, decimal startingPrice, DateTime start, DateTime end, string category, string subCategory, CancellationToken ct = default)
    {
        if (end <= start) throw new ArgumentException("EndTime must be after StartTime");
        var seller = await _userManager.FindByIdAsync(sellerId) ?? throw new InvalidOperationException("Seller not found");

        var item = new AuctionItem
        {
            Title = title,
            Description = description,
            StartingPrice = startingPrice,
            CurrentPrice = startingPrice,
            StartTime = start.ToUniversalTime(),
            EndTime = end.ToUniversalTime(),
            SellerId = seller.Id,
             Category = category,
              SubCategory = subCategory
        };

        await _repo.AddAsync(item, ct);
        await _repo.SaveChangesAsync(ct);
        return item;
    }

    public async Task<(bool ok, string? error)> PlaceBidAsync(int auctionId, string bidderId, decimal amount, CancellationToken ct = default)
    {
        var auction = await _repo.GetByIdAsync(auctionId, includeBids: true, ct);
        if (auction is null) return (false, "Auction not found");

        var now = DateTime.UtcNow;
        if (auction.IsClosed || now < auction.StartTime || now >= auction.EndTime) return (false, "Auction not accepting bids");
        if (amount <= auction.CurrentPrice) return (false, "Bid must be higher than current price");

        var bidder = await _userManager.FindByIdAsync(bidderId);
        if (bidder is null) return (false, "Bidder not found");

        var bid = new Bid
        {
            AuctionItemId = auction.Id,
            BidderId = bidder.Id,
            Amount = amount,
            Time = now
        };

        await _repo.AddBidAsync(bid, ct);

        // update current price; RowVersion (timestamp) on AuctionItem will make SaveChanges throw
        auction.CurrentPrice = amount;
        await _repo.UpdateAsync(auction, ct);

        try
        {
            await _repo.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // concurrency happened (someone else updated the auction between read & save)
            return (false, "Another bid was processed just now — please refresh and try again.");
        }

        return (true, null);
    }
}
