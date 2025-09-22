using AuctionApi.Data;
using AuctionApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Repositories;

public class AuctionRepository : IAuctionRepository
{
    private readonly ApplicationDbContext _db;

    public AuctionRepository(ApplicationDbContext db) => _db = db;

    public Task<AuctionItem?> GetByIdAsync(int id, bool includeBids = false, CancellationToken ct = default)
    {
        IQueryable<AuctionItem> q = _db.AuctionItems.Include(a => a.Seller);
        if (includeBids)
            q = q.Include(a => a.Bids).ThenInclude(b => b.Bidder);

        return q.FirstOrDefaultAsync(a => a.Id == id, ct);
    }

    public Task<List<AuctionItem>> GetActiveAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        return _db.AuctionItems
            .Include(a => a.Seller)
            .Include(a => a.Bids)
            .Where(a => !a.IsClosed && a.StartTime <= now && a.EndTime > now)
            .OrderBy(a => a.EndTime)
            .ToListAsync(ct);
    }

    public async Task AddAsync(AuctionItem item, CancellationToken ct = default)
    {
        await _db.AuctionItems.AddAsync(item, ct);
    }

    public Task UpdateAsync(AuctionItem item, CancellationToken ct = default)
    {
        _db.AuctionItems.Update(item);
        return Task.CompletedTask;
    }

    // new delete implementation
    public Task DeleteAsync(AuctionItem item, CancellationToken ct = default)
    {
        _db.AuctionItems.Remove(item);
        return Task.CompletedTask;
    }

    public async Task AddBidAsync(Bid bid, CancellationToken ct = default)
    {
        await _db.Bids.AddAsync(bid, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}
