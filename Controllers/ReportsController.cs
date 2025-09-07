using AuctionApi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,Seller")] // Admins & Sellers can see reports
public class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // Auction performance report (bids, final price, winner)
    [HttpGet("auctions")]
    public async Task<ActionResult> GetAuctionReport(CancellationToken ct)
    {
        var report = await _db.AuctionItems
            .Include(a => a.Bids)
            .Include(a => a.Seller)
            .Select(a => new
            {
                a.Id,
                a.Title,
                Seller = a.Seller.FullName,
                a.StartingPrice,
                a.WinningBidAmount,
                BidCount = a.Bids.Count,
                IsClosed = a.IsClosed
            })
            .OrderByDescending(a => a.Id)
            .ToListAsync(ct);

        return Ok(report);
    }

    // User activity report (bids placed & auctions created)
    [HttpGet("users")]
    [Authorize(Roles = "Admin")] // only Admins see all users
    public async Task<ActionResult> GetUserActivityReport(CancellationToken ct)
    {
        var report = await _db.Users
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                AuctionsCreated = _db.AuctionItems.Count(a => a.SellerId == u.Id),
                BidsPlaced = _db.Bids.Count(b => b.BidderId == u.Id)
            })
            .OrderByDescending(x => x.AuctionsCreated + x.BidsPlaced)
            .ToListAsync(ct);

        return Ok(report);
    }

    // Revenue trends (completed transactions grouped by month)
    [HttpGet("revenue")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> GetRevenueReport(CancellationToken ct)
    {
        var report = await _db.Transactions
            .Where(t => t.Status == Models.TransactionStatus.Completed)
            .GroupBy(t => new { t.CreatedAt.Year, t.CreatedAt.Month })
            .Select(g => new
            {
                Year = g.Key.Year,
                Month = g.Key.Month,
                TotalRevenue = g.Sum(t => t.Amount),
                Transactions = g.Count()
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync(ct);

        return Ok(report);
    }
}
