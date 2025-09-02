using AuctionApi.DTOs;
using AuctionApi.Hubs;
using AuctionApi.Repositories;
using AuctionApi.Services;
using Microsoft.AspNetCore.Authorization;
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

    public BidsController(IAuctionService service, IAuctionRepository repo, IHubContext<BidHub> hub)
    {
        _service = service;
        _repo = repo;
        _hub = hub;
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
            // notify listeners in this auction group
            await _hub.Clients.Group($"auction-{auctionId}")
                .SendAsync("BidPlaced", new
                {
                    AuctionId = auctionId,
                    CurrentPrice = a.CurrentPrice
                }, ct);
        }

        return Accepted();
    }
}
