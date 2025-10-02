using AuctionApi.DTOs;
using AuctionApi.Models;
using AuctionApi.Repositories;
using AuctionApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuctionsController : ControllerBase
{
    private readonly IAuctionRepository _repo;
    private readonly IAuctionService _service;

    public AuctionsController(IAuctionRepository repo, IAuctionService service)
    {
        _repo = repo;
        _service = service;
    }


    [HttpGet("active")]
    [AllowAnonymous]
    public async Task<ActionResult<List<AuctionItemDto>>> GetActive(CancellationToken ct)
    {
        var list = await _repo.GetActiveAsync(ct);
        var dto = list.Select(a => new AuctionItemDto(
            a.Id, a.Title, a.Description, a.CurrentPrice, a.StartTime, a.EndTime, a.SellerId, a.Seller.FullName, a.IsClosed, a.Bids.Count, a.Category, a.SubCategory,a.ImageUrl
        )).ToList();
        return Ok(dto);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<AuctionItemDto>> GetById(int id, CancellationToken ct)
    {
        var a = await _repo.GetByIdAsync(id, includeBids: true, ct);
        if (a is null) return NotFound();

        return Ok(new AuctionItemDto(a.Id, a.Title, a.Description, a.CurrentPrice, a.StartTime, a.EndTime, a.SellerId, a.Seller.FullName, a.IsClosed, a.Bids.Count , a.Category, a.SubCategory , a.ImageUrl ));
    }

    // restrict create to Seller and Admin roles (safer by default)
    [HttpPost]
    [Authorize(Roles = "Seller,Admin")]
    [RequestSizeLimit(10_000_000)] // 10MB limit
    public async Task<ActionResult<AuctionItemDto>> Create(
     [FromForm] CreateAuctionRequest req, CancellationToken ct)
    {
        var sellerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        string? imageUrl = null;

        if (req.Image != null && req.Image.Length > 0)
        {
            var fileName = $"{Guid.NewGuid()}_{req.Image.FileName}";
            var filePath = Path.Combine("wwwroot/images", fileName);

            Directory.CreateDirectory("wwwroot/images");
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await req.Image.CopyToAsync(stream, ct);
            }

            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            imageUrl = $"{baseUrl}/images/{fileName}";
        }


        var a = await _service.CreateAuctionAsync(
            sellerId, req.Title, req.Description, req.StartingPrice,
            req.StartTime, req.EndTime, req.Category, req.SubCategory, ct);

        a.ImageUrl = imageUrl;

        await _repo.UpdateAsync(a, ct);   // ✅ add this
        await _repo.SaveChangesAsync(ct); // ✅ add this

        var dto = new AuctionItemDto(
            a.Id, a.Title, a.Description, a.CurrentPrice,
            a.StartTime, a.EndTime, a.SellerId, a.Seller.FullName,
            a.IsClosed, 0, a.Category, a.SubCategory, a.ImageUrl
        );

        return CreatedAtAction(nameof(GetById), new { id = a.Id }, dto);
    }


    // ✅ Update auction (only seller or admin, if not closed)
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAuctionRequest req, CancellationToken ct)
    {
        var auction = await _repo.GetByIdAsync(id, ct: ct);
        if (auction is null) return NotFound();

        // only seller or admin can update
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (auction.SellerId != userId && !User.IsInRole("Admin"))
            return Forbid();

        if (auction.IsClosed) return BadRequest("Auction already closed.");

        if (req.Title is not null) auction.Title = req.Title;
        if (req.Description is not null) auction.Description = req.Description;
        if (req.EndTime.HasValue) auction.EndTime = req.EndTime.Value.ToUniversalTime();

        await _repo.UpdateAsync(auction, ct);
        await _repo.SaveChangesAsync(ct);

        return Ok(new AuctionItemDto(
            auction.Id, auction.Title, auction.Description, auction.CurrentPrice,
            auction.StartTime, auction.EndTime, auction.SellerId, auction.Seller.FullName, auction.IsClosed, auction.Bids.Count ,auction.Category ,auction.SubCategory, auction.ImageUrl
        ));
    }
    // Delete auction (admin, or seller if no bids)
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var auction = await _repo.GetByIdAsync(id, includeBids: true, ct: ct);
        if (auction is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (auction.SellerId != userId && !User.IsInRole("Admin"))
            return Forbid();

        if (auction.Bids.Any()) return BadRequest("Cannot delete auction with existing bids.");
        if (auction.IsClosed) return BadRequest("Cannot delete a closed auction.");

        await _repo.DeleteAsync(auction, ct);
        await _repo.SaveChangesAsync(ct);

        return NoContent();
    }

}
