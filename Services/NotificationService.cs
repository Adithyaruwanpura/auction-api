using AuctionApi.Data;
using AuctionApi.Models;

namespace AuctionApi.Services
{
    // Interface
    public interface INotificationService
    {
        Task CreateAsync(string userId, string title, string message);
    }

    // Implementation
    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _db;

        public NotificationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task CreateAsync(string userId, string title, string message)
        {
            var note = new Notification
            {
                UserId = userId,
                Title = title,
                Message = message
            };

            _db.Notifications.Add(note);
            await _db.SaveChangesAsync();
        }
    }
}
