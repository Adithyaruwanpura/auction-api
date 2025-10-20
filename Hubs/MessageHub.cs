using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace AuctionApi.Hubs
{
    public class MessageHub : Hub
    {
        public async Task SendMessage(string receiverId, string message)
        {
            var senderId = Context.UserIdentifier!;
            await Clients.User(receiverId).SendAsync("ReceiveMessage", senderId, message, DateTime.UtcNow);
        }
    }
}
