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
            a.Id, a.Title, a.Description, a.CurrentPrice, a.StartTime, a.EndTime, a.SellerId, a.Seller.FullName, a.IsClosed
        )).ToList();
        return Ok(dto);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<AuctionItemDto>> GetById(int id, CancellationToken ct)
    {
        var a = await _repo.GetByIdAsync(id, includeBids: true, ct);
        if (a is null) return NotFound();

        return Ok(new AuctionItemDto(a.Id, a.Title, a.Description, a.CurrentPrice, a.StartTime, a.EndTime, a.SellerId, a.Seller.FullName, a.IsClosed));
    }

    // restrict create to Seller and Admin roles (safer by default)
    [HttpPost]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<AuctionItemDto>> Create([FromBody] CreateAuctionRequest req, CancellationToken ct)
    {
        var sellerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var a = await _service.CreateAuctionAsync(sellerId, req.Title, req.Description, req.StartingPrice, req.StartTime, req.EndTime, ct);
        var dto = new AuctionItemDto(a.Id, a.Title, a.Description, a.CurrentPrice, a.StartTime, a.EndTime, a.SellerId, a.Seller.FullName, a.IsClosed);

        return CreatedAtAction(nameof(GetById), new { id = a.Id }, dto);
    }
}
