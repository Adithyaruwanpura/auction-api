using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AuctionApi.Hubs;

[Authorize]
public class BidHub : Hub
{
    // Join a group per-auction to get live updates
    public Task JoinAuctionGroup(string auctionId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"auction-{auctionId}");

    public Task LeaveAuctionGroup(string auctionId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"auction-{auctionId}");
}
