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

    public BidsController(
        IAuctionService service,
        IAuctionRepository repo,
        IHubContext<BidHub> hub,
        UserManager<ApplicationUser> userManager)
    {
        _service = service;
        _repo = repo;
        _hub = hub;
        _userManager = userManager;
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> PlaceBid(int auctionId, PlaceBidRequest req, CancellationToken ct)
    {
        var bidderId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var (ok, error) = await _service.PlaceBidAsync(auctionId, bidderId, req.Amount, ct);
        if (!ok) return BadRequest(new { error });

        var a = await _repo.GetByIdAsync(auctionId, includeBids: true, ct);
        if (a is not null)
        {
            var bidder = await _userManager.FindByIdAsync(bidderId);

            // notify listeners in this auction group
            await _hub.Clients.Group($"auction-{auctionId}")
                .SendAsync("BidPlaced", new
                {
                    AuctionId = auctionId,
                    CurrentPrice = a.CurrentPrice,
                    BidderName = bidder?.FullName ?? bidder?.UserName ?? "Anonymous",
                    Amount = req.Amount,
                    Time = DateTime.UtcNow
                }, ct);
        }

        return Accepted();
    }
}
