using AuctionApi.Data;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public TransactionsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // Get all transactions for the logged-in user (Buyer)
    [HttpGet("my")]
    [Authorize(Roles = "Bidder,Seller,Admin")]
    public async Task<ActionResult<List<Transaction>>> GetMyTransactions(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var tx = await _db.Transactions
            .Include(t => t.AuctionItem)
            .Where(t => t.BuyerId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        return Ok(tx);
    }

    // Get all transactions (Admin only)
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<Transaction>>> GetAll(CancellationToken ct)
    {
        var tx = await _db.Transactions
            .Include(t => t.AuctionItem)
            .Include(t => t.Buyer)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        return Ok(tx);
    }

    // Mark transaction as completed (simulate payment success)
    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = "Admin, Bidder")]
    public async Task<IActionResult> Complete(int id, CancellationToken ct)
    {
        var tx = await _db.Transactions.FindAsync(new object?[] { id }, ct);
        if (tx is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (tx.BuyerId != userId && !User.IsInRole("Admin"))
            return Forbid();

        if (tx.Status != TransactionStatus.Pending)
            return BadRequest("Transaction already processed.");

        tx.Status = TransactionStatus.Completed;
        await _db.SaveChangesAsync(ct);

        return Ok(new { message = "Transaction completed successfully." });
    }

    // Mark transaction as failed (simulate payment fail)
    [HttpPost("{id:int}/fail")]
    [Authorize(Roles = "Admin, Bidder")]
    public async Task<IActionResult> Fail(int id, CancellationToken ct)
    {
        var tx = await _db.Transactions.FindAsync(new object?[] { id }, ct);
        if (tx is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (tx.BuyerId != userId && !User.IsInRole("Admin"))
            return Forbid();

        if (tx.Status != TransactionStatus.Pending)
            return BadRequest("Transaction already processed.");

        tx.Status = TransactionStatus.Failed;
        await _db.SaveChangesAsync(ct);

        return Ok(new { message = "Transaction marked as failed." });
    }
}
