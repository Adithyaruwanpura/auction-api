using AuctionApi.Data;
using AuctionApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Services;

public class AuctionClosingService : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<AuctionClosingService> _logger;
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(60); // run every 60 seconds

    public AuctionClosingService(IServiceProvider sp, ILogger<AuctionClosingService> logger)
    {
        _sp = sp;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AuctionClosingService starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessClosures(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while closing auctions");
            }

            await Task.Delay(_pollInterval, stoppingToken);
        }

        _logger.LogInformation("AuctionClosingService stopping.");
    }

    private async Task ProcessClosures(CancellationToken ct)
    {
        using var scope = _sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var now = DateTime.UtcNow;

        // fetch auctions that ended but not yet closed
        var toClose = await db.AuctionItems
            .Include(a => a.Bids).ThenInclude(b => b.Bidder)
            .Include(a => a.Seller)
            .Where(a => !a.IsClosed && a.EndTime <= now)
            .ToListAsync(ct);

        if (toClose.Count == 0) return;

        _logger.LogInformation("Found {count} auctions to close", toClose.Count);

        foreach (var auction in toClose)
        {
            var highestBid = auction.Bids
                .OrderByDescending(b => b.Amount)
                .ThenBy(b => b.Time)
                .FirstOrDefault();

            if (highestBid is null)
            {
                // No bids — close auction
                auction.IsClosed = true;
                auction.WinnerId = null;
                auction.WinningBidAmount = null;

                _logger.LogInformation("Auction {id} closed with no bids", auction.Id);

                // Notify seller
                if (!string.IsNullOrEmpty(auction.Seller.Email))
                {
                    await emailService.SendEmailAsync(
                        auction.Seller.Email,
                        $"Auction Closed: {auction.Title}",
                        $"Your auction '{auction.Title}' has ended with no bids."
                    );
                }
            }
            else
            {
                auction.IsClosed = true;
                auction.WinnerId = highestBid.BidderId;
                auction.WinningBidAmount = highestBid.Amount;

                // create a transaction record (payment pending)
                var tx = new Transaction
                {
                    AuctionItemId = auction.Id,
                    BuyerId = highestBid.BidderId,
                    Amount = highestBid.Amount,
                    Status = TransactionStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };
                await db.Transactions.AddAsync(tx, ct);

                _logger.LogInformation(
                    "Auction {id} closed. Winner: {winner} Amount: {amt}",
                    auction.Id, highestBid.BidderId, highestBid.Amount
                );

                // Notify winner
                if (!string.IsNullOrEmpty(highestBid.Bidder.Email))
                {
                    await emailService.SendEmailAsync(
                        highestBid.Bidder.Email,
                        $"🎉 You won the auction: {auction.Title}",
                        $"Congratulations! You won '{auction.Title}' with a bid of {highestBid.Amount:C}. Please complete your payment."
                    );
                }

                // Notify seller
                if (!string.IsNullOrEmpty(auction.Seller.Email))
                {
                    await emailService.SendEmailAsync(
                        auction.Seller.Email,
                        $"Auction Sold: {auction.Title}",
                        $"Your auction '{auction.Title}' has ended. Winner: {highestBid.Bidder.Email}, Final Price: {highestBid.Amount:C}."
                    );
                }
            }

            db.AuctionItems.Update(auction);
        }

        await db.SaveChangesAsync(ct);
    }
}
