using AuctionApi.Data;
using AuctionApi.DTOs;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using AuctionApi.Services;

namespace AuctionApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ShippingController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IEmailService _emailService;
        private readonly INotificationService _notify;


        public ShippingController(ApplicationDbContext db, IEmailService emailService, INotificationService notify)
        {
            _db = db;
            _emailService = emailService;
            _notify = notify;
        }

        // 🔹 Automatically called after payment success (from webhook or manually)
        [HttpPost("create")]
        [Authorize(Roles = "Admin,Bidder")]
        public async Task<IActionResult> CreateShipping([FromBody] int transactionId)
        {
            var tx = await _db.Transactions
                .Include(t => t.AuctionItem)
                .FirstOrDefaultAsync(t => t.Id == transactionId);

            if (tx == null)
                return NotFound("Transaction not found.");

            if (await _db.Shippings.AnyAsync(s => s.TransactionId == tx.Id))
                return BadRequest("Shipping already exists for this transaction.");

            // Create placeholder shipping
            var shipping = new Shipping
            {
                TransactionId = tx.Id,
                ReceiverName = tx.Buyer.FullName,
                Address = "", // bidder will later fill
                Phone = "",
                Status = ShippingStatus.Pending
            };

            _db.Shippings.Add(shipping);
            await _db.SaveChangesAsync();

            return Ok(shipping);
        }

        // 🔹 Bidder updates delivery address after payment
        [HttpPut("update-address/{id}")]
        [Authorize(Roles = "Bidder")]
        public async Task<IActionResult> UpdateAddress(int id, [FromBody] ShippingAddressUpdateDto req)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var shipping = await _db.Shippings
                .Include(s => s.Transaction)
                .ThenInclude(t => t.Buyer)
                .FirstOrDefaultAsync(s => s.Id == id && s.Transaction.BuyerId == userId);

            if (shipping == null)
                return NotFound("Shipping not found.");

            shipping.Address = req.Address;
            shipping.City = req.City;
            shipping.PostalCode = req.PostalCode;
            shipping.Phone = req.Phone;
            shipping.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return Ok(new { message = "Address updated successfully" });
        }


        // 🔹 Seller updates courier info and marks status
        // ✅ Seller updates courier info + tracking number + status
        [HttpPut("update-status/{id}")]
        [Authorize(Roles = "Seller,Admin")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] ShippingUpdateDto req)
        {
            var shipping = await _db.Shippings
                .Include(s => s.Transaction)
                .ThenInclude(t => t.AuctionItem)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (shipping == null)
                return NotFound("Shipping not found.");

            if (!string.IsNullOrEmpty(req.Courier))
                shipping.Courier = req.Courier;
            if (!string.IsNullOrEmpty(req.TrackingNumber))
                shipping.TrackingNumber = req.TrackingNumber;
            if (req.Status != null)
                shipping.Status = req.Status.Value;

            shipping.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            // ✅ Notify buyer about shipment update
            var buyer = await _db.Users.FindAsync(shipping.Transaction.BuyerId);
            if (buyer != null && !string.IsNullOrEmpty(buyer.Email))
            {
                var body = EmailTemplates.ShipmentUpdateForBuyer(
                    buyer.FullName,
                    shipping.Transaction.AuctionItem.Title,
                    shipping.Status.ToString(),
                    shipping.TrackingNumber ?? "N/A"
                );
                await _emailService.SendEmailAsync(buyer.Email, "🚚 Shipment Update", body);
            }
            await _notify.CreateAsync(shipping.Transaction.BuyerId, "🚚 Shipment Update",
            $"Your item '{shipping.Transaction.AuctionItem.Title}' is now '{shipping.Status}'.");


            return Ok(new { message = "Shipping updated successfully" });
        }

        // 🔹 Bidder can view their shipments
        [HttpGet("my")]
        [Authorize(Roles = "Bidder")]
        public async Task<IActionResult> GetMyShipments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var shipments = await _db.Shippings
                .Include(s => s.Transaction)
                .ThenInclude(t => t.AuctionItem)
                .Where(s => s.Transaction.BuyerId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return Ok(shipments);
        }

        // 🔹 Seller can view shipments of their sold items
        // ✅ Seller can view shipments of their sold items (with buyer delivery info)
        [HttpGet("seller")]
        [Authorize(Roles = "Seller,Admin")]
        public async Task<IActionResult> GetSellerShipments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var shipments = await _db.Shippings
                .Include(s => s.Transaction)
                    .ThenInclude(t => t.AuctionItem)
                .Include(s => s.Transaction)
                    .ThenInclude(t => t.Buyer)
                .Where(s => s.Transaction.AuctionItem.SellerId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .Select(s => new
                {
                    s.Id,
                    s.Courier,
                    s.TrackingNumber,
                    s.Status,
                    s.CreatedAt,
                    AuctionTitle = s.Transaction.AuctionItem.Title,
                    BuyerName = s.Transaction.Buyer.FullName,
                    BuyerPhone = s.Phone ?? s.Transaction.Buyer.Phone ?? "N/A",
                    BuyerAddress = s.Address,
                    BuyerCity = s.City,
                    BuyerPostalCode = s.PostalCode
                })
                .ToListAsync();

            return Ok(shipments);
        }

        // 🔹 Admin can view all shipments
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAll()
        {
            var shipments = await _db.Shippings
                .Include(s => s.Transaction)
                .ThenInclude(t => t.AuctionItem)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return Ok(shipments);
        }
    }
}
