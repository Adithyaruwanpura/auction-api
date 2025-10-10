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

    [HttpGet("seller-summary")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult> GetSellerSummary(CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;

        // ✅ Total revenue (Completed payments)
        var totalRevenue = await _db.Transactions
            .Where(t => t.Status == Models.TransactionStatus.Completed && t.AuctionItem.SellerId == userId)
            .SumAsync(t => (decimal?)t.Amount, ct) ?? 0;

        // ✅ Pending payments count
        var pendingPayments = await _db.Transactions
            .CountAsync(t => t.Status == Models.TransactionStatus.Pending && t.AuctionItem.SellerId == userId, ct);

        // ✅ Active auctions count
        var activeAuctions = await _db.AuctionItems
            .CountAsync(a => a.SellerId == userId && !a.IsClosed, ct);

        // ✅ Monthly revenue trend (load then format in memory)
        var monthlyRevenue = await _db.Transactions
            .Include(t => t.AuctionItem)
            .Where(t => t.Status == Models.TransactionStatus.Completed && t.AuctionItem.SellerId == userId)
            .GroupBy(t => new { t.CreatedAt.Year, t.CreatedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Revenue = g.Sum(t => t.Amount)
            })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToListAsync(ct);

        // ✅ Do string formatting in memory (not SQL)
        var monthlyRevenueFormatted = monthlyRevenue
            .Select(x => new
            {
                label = $"{x.Year}-{x.Month:D2}",
                revenue = x.Revenue
            })
            .ToList();

        return Ok(new
        {
            totalRevenue,
            pendingPayments,
            activeAuctions,
            monthlyRevenue = monthlyRevenueFormatted
        });
    }

}
