using AuctionApi.Models;

namespace AuctionApi.Repositories;

public interface IAuctionRepository
{
    Task<AuctionItem?> GetByIdAsync(int id, bool includeBids = false, CancellationToken ct = default);
    Task<List<AuctionItem>> GetActiveAsync(CancellationToken ct = default);
    Task AddAsync(AuctionItem item, CancellationToken ct = default);
    Task UpdateAsync(AuctionItem item, CancellationToken ct = default);
    Task DeleteAsync(AuctionItem item, CancellationToken ct = default);
    Task AddBidAsync(Bid bid, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
