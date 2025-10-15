// Controllers/UsersController.cs
using AuctionApi.Data;
using AuctionApi.Models;
using AuctionApi.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public UsersController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: api/users/me/bids
    [HttpGet("me/bids")]
    public async Task<ActionResult<IEnumerable<object>>> GetMyBids(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var bids = await _db.Bids
            .Where(b => b.BidderId == userId)
            .Include(b => b.AuctionItem)
            .OrderByDescending(b => b.Time)
            .Select(b => new {
                id = b.Id,
                auctionId = b.AuctionItemId,
                auctionTitle = b.AuctionItem.Title,
                amount = b.Amount,
                time = b.Time,
                currentAuctionPrice = b.AuctionItem.CurrentPrice,
                auctionEndTime = b.AuctionItem.EndTime
            })
            .ToListAsync(ct);

        return Ok(bids);
    }

    // GET: api/users/me/bids/count
    [HttpGet("me/bids/count")]
    public async Task<ActionResult<object>> GetMyBidsCount(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var count = await _db.Bids.CountAsync(b => b.BidderId == userId, ct);
        return Ok(new { count });
    }

    // GET: api/users/me/won
    [HttpGet("me/won")]
    public async Task<ActionResult<IEnumerable<object>>> GetMyWonItems(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var auctions = await _db.AuctionItems
            .Where(a => a.WinnerId == userId)
            .Select(a => new {
                auctionId = a.Id,
                title = a.Title,
                winningPrice = a.WinningBidAmount,
                endTime = a.EndTime,
                imageUrl = a.ImageUrl,
                isPaid = a.IsPaid

            })
            .ToListAsync(ct);

        return Ok(auctions);
    }

    [HttpGet("me/won/count")]
    public async Task<ActionResult<object>> GetMyWonCount(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();
        var count = await _db.AuctionItems.CountAsync(a => a.WinnerId == userId, ct);
        return Ok(new { count });
    }

    // GET: api/users/me/profile
    [HttpGet("me/profile")]
    public async Task<ActionResult<object>> GetMyProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _db.Users
            .Where(u => u.Id == userId)
            .Select(u => new {
                id = u.Id,
                fullName = u.FullName,
                email = u.Email,
                address = u.Address,
                city = u.City,
                country = u.Country,
                postalCode = u.PostalCode,
                phone = u.Phone,
                bio = u.Bio
            })
            .SingleOrDefaultAsync();

        if (user == null) return NotFound();
        return Ok(user);
    }


    // DELETE: api/users/me/bids/{bidId}
    [HttpDelete("me/bids/{bidId:int}")]
    public async Task<IActionResult> CancelBid(int bidId, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var bid = await _db.Bids.Include(b => b.AuctionItem).FirstOrDefaultAsync(b => b.Id == bidId && b.BidderId == userId, ct);
        if (bid == null) return NotFound();

        // Business rule: allow cancel only if auction not closed and optionally before end
        if (bid.AuctionItem.IsClosed) return BadRequest("Cannot cancel bid for closed auction.");

        _db.Bids.Remove(bid);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPut("me/profile")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] ApplicationUser updatedUser)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var user = await _db.Users.FindAsync(userId);
        if (user == null) return NotFound();

        user.FullName = updatedUser.FullName ?? user.FullName;
        user.Address = updatedUser.Address ?? user.Address;
        user.City = updatedUser.City ?? user.City;
        user.Country = updatedUser.Country ?? user.Country;
        user.PostalCode = updatedUser.PostalCode ?? user.PostalCode;
        user.Phone = updatedUser.Phone ?? user.Phone;
        user.Bio = updatedUser.Bio ?? user.Bio;

        await _db.SaveChangesAsync();
        return Ok(new { message = "Profile updated successfully!" });
    }


}
