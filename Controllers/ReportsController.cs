using AuctionApi.Data;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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
    .SumAsync(t => (decimal?)t.SellerPayout, ct) ?? 0;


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

    [HttpGet("seller-analytics")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult> GetSellerAnalytics(CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;

        // ✅ Completed shipments (Delivered)
        var completedShipments = await _db.Shippings
            .CountAsync(s => s.Transaction.AuctionItem.SellerId == userId && s.Status == ShippingStatus.Delivered, ct);

        // ✅ Pending shipments (Not delivered)
        var pendingShipments = await _db.Shippings
            .CountAsync(s => s.Transaction.AuctionItem.SellerId == userId && s.Status != ShippingStatus.Delivered, ct);

        // ✅ Total payout (Seller revenue)
        var totalPayout = await _db.Transactions
            .Where(t => t.Status == Models.TransactionStatus.Completed && t.AuctionItem.SellerId == userId)
            .SumAsync(t => (decimal?)t.SellerPayout, ct) ?? 0;

        // ✅ Monthly shipment trend
        var monthlyShipmentsRaw = await _db.Shippings
            .Where(s => s.Transaction.AuctionItem.SellerId == userId)
            .GroupBy(s => new { s.CreatedAt.Year, s.CreatedAt.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Count = g.Count()
            })
            .OrderBy(x => x.Year)
            .ThenBy(x => x.Month)
            .ToListAsync(ct);

        // ✅ Do the string formatting in memory (so EF doesn’t try to translate it)
        var monthlyShipments = monthlyShipmentsRaw
            .Select(x => new
            {
                Label = $"{x.Year}-{x.Month:D2}",
                Count = x.Count
            })
            .ToList();

        return Ok(new
        {
            completedShipments,
            pendingShipments,
            totalPayout,
            monthlyShipments
        });
    }



    [HttpGet("seller-pdf")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> GetSellerReportPdf(CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value!;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user == null) return NotFound("User not found");

        // ✅ Get data for PDF
        var transactions = await _db.Transactions
            .Include(t => t.AuctionItem)
            .Where(t => t.AuctionItem.SellerId == userId && t.Status == Models.TransactionStatus.Completed)
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .ToListAsync(ct);

        var totalRevenue = transactions.Sum(t => t.Amount);

        // ✅ Generate PDF
        var pdfStream = new MemoryStream();
        var dateNow = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(12));
                page.PageColor(Colors.White);

                page.Header().Row(row =>
                {
                    row.ConstantItem(80).Height(80).Image(Placeholders.Image(60, 60)); // logo placeholder
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Seller Revenue Report").Bold().FontSize(20).FontColor(Colors.Blue.Medium);
                        col.Item().Text($"Generated: {dateNow}").FontSize(10).FontColor(Colors.Grey.Darken1);
                        col.Item().Text($"Seller: {user.FullName} ({user.Email})").FontSize(10);
                    });
                });

                page.Content().Column(col =>
                {
                    col.Spacing(15);

                    col.Item().BorderBottom(1).PaddingBottom(5).Text("Summary").Bold().FontSize(16);
                    col.Item().Text($"Total Completed Transactions: {transactions.Count}");
                    col.Item().Text($"Total Revenue: ${totalRevenue:F2}");

                    if (transactions.Any())
                    {
                        col.Item().PaddingTop(15).BorderBottom(1).PaddingBottom(5).Text("Recent Transactions").Bold().FontSize(16);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(60);
                                cols.RelativeColumn(3);
                                cols.RelativeColumn(2);
                                cols.RelativeColumn(2);
                                cols.RelativeColumn(2);
                            });

                            // Header Row
                            table.Header(header =>
                            {
                                header.Cell().Text("#").Bold();
                                header.Cell().Text("Auction Title").Bold();
                                header.Cell().Text("Amount").Bold();
                                header.Cell().Text("Date").Bold();
                                header.Cell().Text("Status").Bold();
                            });

                            // Data Rows
                            int index = 1;
                            foreach (var t in transactions)
                            {
                                table.Cell().Text(index++.ToString());
                                table.Cell().Text(t.AuctionItem.Title ?? "N/A");
                                table.Cell().Text($"${t.Amount:F2}");
                                table.Cell().Text(t.CreatedAt.ToString("yyyy-MM-dd"));
                                table.Cell().Text(t.Status.ToString());
                            }
                        });
                    }
                    else
                    {
                        col.Item().PaddingTop(20).Text("No transactions found.").Italic().FontColor(Colors.Grey.Medium);
                    }
                });

                page.Footer().AlignCenter().Text(txt =>
                {
                    txt.Span("© 2025 Auction System | Generated automatically").FontSize(9).FontColor(Colors.Grey.Medium);
                });
            });
        });

        doc.GeneratePdf(pdfStream);
        pdfStream.Position = 0;

        return File(pdfStream, "application/pdf", "SellerReport.pdf");
    }


    // Admin overview dashboard data
    [HttpGet("admin-summary")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult> GetAdminSummary(CancellationToken ct)
    {
        // Total Users
        var totalUsers = await _db.Users.CountAsync(ct);

        // Count roles
        var sellerCount = await (from user in _db.Users
                                 join userRole in _db.UserRoles on user.Id equals userRole.UserId
                                 join role in _db.Roles on userRole.RoleId equals role.Id
                                 where role.Name == "Seller"
                                 select user).CountAsync(ct);

        var bidderCount = await (from user in _db.Users
                                 join userRole in _db.UserRoles on user.Id equals userRole.UserId
                                 join role in _db.Roles on userRole.RoleId equals role.Id
                                 where role.Name == "Bidder"
                                 select user).CountAsync(ct);

        // Auctions
        var activeAuctions = await _db.AuctionItems.CountAsync(a => !a.IsClosed, ct);
        var closedAuctions = await _db.AuctionItems.CountAsync(a => a.IsClosed, ct);

        // Transactions
        var totalTransactions = await _db.Transactions.CountAsync(ct);
        var completedTransactions = await _db.Transactions
            .CountAsync(t => t.Status == Models.TransactionStatus.Completed, ct);
        var totalRevenue = await _db.Transactions
            .Where(t => t.Status == Models.TransactionStatus.Completed)
            .SumAsync(t => (decimal?)t.Amount, ct) ?? 0;

        // 🆕 Platform revenue (admin income)
        var totalPlatformRevenue = await _db.Transactions
            .Where(t => t.Status == Models.TransactionStatus.Completed)
            .SumAsync(t => (decimal?)t.PlatformFee, ct) ?? 0;

        // Top 5 sellers by total revenue
        var topSellers = await _db.Transactions
            .Include(t => t.AuctionItem)
            .ThenInclude(a => a.Seller)
            .Where(t => t.Status == Models.TransactionStatus.Completed)
            .GroupBy(t => new { t.AuctionItem.SellerId, t.AuctionItem.Seller.FullName })
            .Select(g => new
            {
                SellerName = g.Key.FullName,
                TotalRevenue = g.Sum(t => t.Amount)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .Take(5)
            .ToListAsync(ct);

        // Revenue by category
        var revenueByCategory = await _db.Transactions
            .Include(t => t.AuctionItem)
            .Where(t => t.Status == Models.TransactionStatus.Completed && t.AuctionItem.Category != null)
            .GroupBy(t => t.AuctionItem.Category!)
            .Select(g => new
            {
                Category = g.Key,
                Revenue = g.Sum(t => t.Amount)
            })
            .OrderByDescending(x => x.Revenue)
            .ToListAsync(ct);

        return Ok(new
        {
            totalUsers,
            sellerCount,
            bidderCount,
            activeAuctions,
            closedAuctions,
            totalTransactions,
            completedTransactions,
            totalRevenue,
            platformRevenue = totalPlatformRevenue, // 🧾 Admin income
            topSellers,
            revenueByCategory
        });
    }


}
