using AuctionApi.DTOs;
using AuctionApi.Hubs;
using AuctionApi.Models;
using AuctionApi.Repositories;
using AuctionApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;


namespace AuctionApi.Controllers;

[ApiController]
[Route("api/auctions/{auctionId:int}/[controller]")]
public class BidsController : ControllerBase
{
    private readonly IAuctionService _service;
    private readonly IAuctionRepository _repo;
    private readonly IHubContext<BidHub> _hub;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailService _emailService;
    private readonly INotificationService _notify;


    public BidsController(
        IAuctionService service,
        IAuctionRepository repo,
        IHubContext<BidHub> hub,
        UserManager<ApplicationUser> userManager,
        IEmailService emailService, INotificationService notify)
        
    {
        _service = service;
        _repo = repo;
        _hub = hub;
        _userManager = userManager;
        _emailService = emailService;
        _notify = notify;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> PlaceBid(int auctionId, PlaceBidRequest req, CancellationToken ct)
    {
        var bidderId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var (ok, error) = await _service.PlaceBidAsync(auctionId, bidderId, req.Amount, ct);
        if (!ok) return BadRequest(new { error });

        // ✅ Fetch auction + seller info for email
        var auction = await _repo.GetByIdAsync(auctionId, includeBids: true, ct);
        if (auction != null)
        {
            var seller = await _userManager.FindByIdAsync(auction.SellerId);
            if (seller != null && !string.IsNullOrEmpty(seller.Email))
            {
                var body = EmailTemplates.NewBidToSeller(seller.FullName, auction.Title, req.Amount);
                await _emailService.SendEmailAsync(seller.Email, "🕑 New Bid Placed", body);
            }

            await _notify.CreateAsync(auction.SellerId, "🕑 New Bid Placed",
            $"A new bid of ${req.Amount:F2} was placed on your item '{auction.Title}'.");

        }


        var a = await _repo.GetByIdAsync(auctionId, includeBids: true, ct);
        var bidder = a?.Bids.LastOrDefault(b => b.BidderId == bidderId)?.Bidder;

        if (a is not null && bidder is not null)
        {
            await _hub.Clients.Group($"auction-{auctionId}")
                .SendAsync("BidPlaced", new
                {
                    AuctionId = auctionId,
                    CurrentPrice = a.CurrentPrice,
                    BidderName = bidder.FullName,
                    Amount = req.Amount,
                    Time = DateTime.UtcNow,
                    BidCount = a.Bids.Count

                }, ct);
        }

        return Accepted();
    }

}
