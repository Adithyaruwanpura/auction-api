using AuctionApi.Data;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using AuctionApi.Hubs;
using AuctionApi.DTOs;

namespace AuctionApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class MessagesController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IHubContext<MessageHub> _hub;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessagesController(ApplicationDbContext db, IHubContext<MessageHub> hub, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _hub = hub;
            _userManager = userManager;
        }


        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] CreateMessageDto dto)
        {
            var senderId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var message = new Message
            {
                SenderId = senderId,           // server sets this
                ReceiverId = dto.ReceiverId,   // from DTO
                Content = dto.Content,         // from DTO
                SentAt = DateTime.UtcNow
            };

            _db.Messages.Add(message);
            await _db.SaveChangesAsync();

            await _hub.Clients.User(message.ReceiverId)
                .SendAsync("ReceiveMessage", senderId, message.Content, message.SentAt);

            return Ok(message);
        }

        [HttpGet("{userId}")]
        public async Task<IActionResult> GetConversation(string userId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var messages = await _db.Messages
                .Where(m => (m.SenderId == currentUserId && m.ReceiverId == userId) ||
                            (m.SenderId == userId && m.ReceiverId == currentUserId))
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            return Ok(messages);
        }

        [HttpGet("inbox")]
        [Authorize] // ✅ changed (remove Roles restriction)
        public async Task<IActionResult> GetInbox()
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var contacts = await _db.Messages
                .Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId)
                .Select(m => new
                {
                    OtherUserId = m.SenderId == currentUserId ? m.ReceiverId : m.SenderId
                })
                .Distinct()
                .ToListAsync();

            var otherUserIds = contacts.Select(c => c.OtherUserId).Distinct().ToList();
            var users = await _db.Users
                .Where(u => otherUserIds.Contains(u.Id))
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email
                })
                .ToListAsync();

            return Ok(users);
        }


    }


}
