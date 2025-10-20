using AuctionApi.Data;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System.Security.Claims;
using ShippingModel = AuctionApi.Models.Shipping;
using AuctionApi.Services;


namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _config;
    private readonly IEmailService _emailService;
    private readonly INotificationService _notify;


    public TransactionsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IConfiguration config, IEmailService emailService, INotificationService notify)
    {
        _db = db;
        _userManager = userManager;
        _config = config;
        _emailService = emailService;
        _notify = notify;

    }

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

    [HttpPost("create-payment-intent")]
    [Authorize(Roles = "Bidder")]
    public async Task<IActionResult> CreatePaymentIntent([FromBody] PaymentRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var auction = await _db.AuctionItems.FindAsync(request.AuctionItemId);

        if (auction is null)
            return NotFound("Auction not found.");

        if (auction.WinnerId != userId)
            return BadRequest("You are not the winner of this auction.");

        // ✅ Reuse pending transaction if exists
        var existingTx = await _db.Transactions
            .FirstOrDefaultAsync(t =>
                t.AuctionItemId == request.AuctionItemId &&
                t.BuyerId == userId &&
                t.Status == TransactionStatus.Pending);

        if (existingTx != null)
        {
            // Create a new Stripe PaymentIntent for the existing transaction
            var reuseOptions = new PaymentIntentCreateOptions
            {
                Amount = (long)(existingTx.Amount * 100),
                Currency = "usd",
                Metadata = new Dictionary<string, string>
            {
                { "TransactionId", existingTx.Id.ToString() },
                { "BuyerId", userId },
                { "AuctionId", existingTx.AuctionItemId.ToString() }
            }
            };

            var reuseService = new PaymentIntentService();
            var reuseIntent = reuseService.Create(reuseOptions);

            return Ok(new
            {
                clientSecret = reuseIntent.ClientSecret,
                transactionId = existingTx.Id,
                reused = true
            });
        }
        // 🧮 Calculate platform fee and seller payout
        var commissionRate = 0.10m; // 10% platform fee
        var platformFee = request.Amount * commissionRate;
        var sellerPayout = request.Amount - platformFee;
        // ✅ Otherwise create a new transaction
        var transaction = new Transaction
        {
            AuctionItemId = auction.Id,
            BuyerId = userId,
            Amount = request.Amount,
            PlatformFee = platformFee,
            SellerPayout = sellerPayout,
            Status = TransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        // ✅ Create Stripe PaymentIntent
        var options = new PaymentIntentCreateOptions
        {
            Amount = (long)(request.Amount * 100),
            Currency = "usd",
            Metadata = new Dictionary<string, string>
        {
            { "TransactionId", transaction.Id.ToString() },
            { "BuyerId", userId },
            { "AuctionId", auction.Id.ToString() }
        }
        };

        var service = new PaymentIntentService();
        var intent = service.Create(options);

        return Ok(new
        {
            clientSecret = intent.ClientSecret,
            transactionId = transaction.Id,
            reused = false
        });
    }


    // ✅ Stripe Webhook (for real payments)
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> StripeWebhook()
    {
        var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
        var stripeSecret = _config["Stripe:WebhookSecret"];

        try
        {
            var stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                stripeSecret
            );

            switch (stripeEvent.Type)
            {
                // ✅ When payment succeeds
                case "payment_intent.succeeded":
                    var succeededIntent = stripeEvent.Data.Object as PaymentIntent;
                    if (succeededIntent?.Metadata.ContainsKey("TransactionId") == true)
                    {
                        int txId = int.Parse(succeededIntent.Metadata["TransactionId"]);
                        var tx = await _db.Transactions
                            .Include(t => t.AuctionItem)
                            .Include(t => t.Buyer)
                            .FirstOrDefaultAsync(t => t.Id == txId);

                        if (tx != null && tx.Status == TransactionStatus.Pending)
                        {
                            // 🧮 Calculate platform fee + seller payout
                            var commissionRate = 0.10m;
                            tx.PlatformFee = tx.Amount * commissionRate;
                            tx.SellerPayout = tx.Amount - tx.PlatformFee;

                            tx.Status = TransactionStatus.Completed;
                            tx.AuctionItem.IsPaid = true;

                            // ✅ Email notifications
                            var seller = await _userManager.FindByIdAsync(tx.AuctionItem.SellerId);
                            if (seller != null && !string.IsNullOrEmpty(seller.Email))
                            {
                                var body = EmailTemplates.PaymentReceivedForSeller(seller.FullName, tx.AuctionItem.Title, tx.Amount);
                                await _emailService.SendEmailAsync(seller.Email, "💳 Payment Received", body);
                            }

                            var buyer = tx.Buyer;
                            if (buyer != null && !string.IsNullOrEmpty(buyer.Email))
                            {
                                var body = EmailTemplates.AuctionWon(buyer.FullName, tx.AuctionItem.Title, tx.Amount);
                                await _emailService.SendEmailAsync(buyer.Email, "🏁 You Won the Auction!", body);
                            }

                            // 🆕 Dashboard Notifications
                            await _notify.CreateAsync(tx.AuctionItem.SellerId,
                                "💳 Payment Received",
                                $"Payment of ${tx.Amount:F2} received for '{tx.AuctionItem.Title}'.");

                            await _notify.CreateAsync(tx.BuyerId!,
                                "✅ Payment Successful",
                                $"You successfully paid ${tx.Amount:F2} for '{tx.AuctionItem.Title}'.");



                            // 🆕 Auto-create shipping if it doesn't exist
                            var existingShipping = await _db.Shippings
                                .FirstOrDefaultAsync(s => s.TransactionId == tx.Id);

                            if (existingShipping == null)
                            {
                                var shipping = new ShippingModel

                                {
                                    TransactionId = tx.Id,
                                    ReceiverName = tx.Buyer.FullName,
                                    Address = "", // bidder will fill later
                                    City = "",
                                    PostalCode = "",
                                    Phone = "",
                                    Status = ShippingStatus.Pending,
                                    CreatedAt = DateTime.UtcNow
                                };

                                _db.Shippings.Add(shipping);
                            }

                            await _db.SaveChangesAsync();
                        }
                    }
                    break;

                // ❌ When payment fails
                case "payment_intent.payment_failed":
                    var failedIntent = stripeEvent.Data.Object as PaymentIntent;
                    if (failedIntent?.Metadata.ContainsKey("TransactionId") == true)
                    {
                        int txId = int.Parse(failedIntent.Metadata["TransactionId"]);
                        var tx = await _db.Transactions.FindAsync(txId);
                        if (tx != null)
                        {
                            tx.Status = TransactionStatus.Failed;
                            await _db.SaveChangesAsync();
                        }
                    }
                    break;
            }

            return Ok();
        }
        catch (StripeException e)
        {
            Console.WriteLine($"⚠️ Stripe webhook error: {e.Message}");
            return BadRequest(new { error = e.Message });
        }
    }



    [HttpGet("seller")]
    [Authorize(Roles = "Seller,Admin")]
    public async Task<ActionResult<List<Transaction>>> GetSellerTransactions(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var tx = await _db.Transactions
            .Include(t => t.AuctionItem)
            .Include(t => t.Buyer)
            .Where(t => t.AuctionItem.SellerId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        return Ok(tx);
    }

    public class PaymentRequest
    {
        public int AuctionItemId { get; set; }
        public decimal Amount { get; set; }
    }
    [HttpPost("create-checkout-session")]
    [Authorize(Roles = "Bidder")]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] PaymentRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var auction = await _db.AuctionItems.FindAsync(request.AuctionItemId);
        if (auction is null)
            return NotFound("Auction not found.");

        // 🧮 Calculate platform fee and seller payout
        var commissionRate = 0.10m; // 10% platform fee
        var platformFee = request.Amount * commissionRate;
        var sellerPayout = request.Amount - platformFee;

        var transaction = new Transaction
        {
            AuctionItemId = auction.Id,
            BuyerId = userId,
            Amount = request.Amount,
            PlatformFee = platformFee,
            SellerPayout = sellerPayout,
            Status = TransactionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _db.Transactions.Add(transaction);
        await _db.SaveChangesAsync();

        var domain = "http://localhost:5173"; // your React app base URL

        var options = new Stripe.Checkout.SessionCreateOptions
        {
            PaymentMethodTypes = new List<string> { "card" },
            LineItems = new List<Stripe.Checkout.SessionLineItemOptions>
        {
            new()
            {
                PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                {
                    UnitAmount = (long)(request.Amount * 100),
                    Currency = "usd",
                    ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                    {
                        Name = auction.Title,
                    },
                },
                Quantity = 1,
            },
        },
            Mode = "payment",
            SuccessUrl = $"{domain}/payment-success?session_id={{CHECKOUT_SESSION_ID}}",
            CancelUrl = $"{domain}/payment-failed",
            Metadata = new Dictionary<string, string>
        {
            { "TransactionId", transaction.Id.ToString() },
            { "BuyerId", userId }
        }
        };

        var service = new Stripe.Checkout.SessionService();
        var session = service.Create(options);

        return Ok(new { sessionId = session.Id });
    }


    [HttpPost("mark-paid")]
    [Authorize(Roles = "Bidder,Admin")]
    public async Task<IActionResult> MarkAsPaid([FromBody] PaymentRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var tx = await _db.Transactions
            .Include(t => t.AuctionItem)
            .Include(t => t.Buyer)
            .FirstOrDefaultAsync(t => t.AuctionItemId == req.AuctionItemId && t.BuyerId == userId);

        if (tx == null) return NotFound("Transaction not found.");

        // 🧮 Calculate fees if not already set
        var commissionRate = 0.10m;
        tx.PlatformFee = tx.Amount * commissionRate;
        tx.SellerPayout = tx.Amount - tx.PlatformFee;

        tx.Status = TransactionStatus.Completed;
        tx.AuctionItem.IsPaid = true;

        // ✅ Email notifications after manual mark-paid
        var seller = await _userManager.FindByIdAsync(tx.AuctionItem.SellerId);
        if (seller != null && !string.IsNullOrEmpty(seller.Email))
        {
            var body = EmailTemplates.PaymentReceivedForSeller(seller.FullName, tx.AuctionItem.Title, tx.Amount);
            await _emailService.SendEmailAsync(seller.Email, "💳 Payment Received", body);
        }

        var buyer = tx.Buyer;
        if (buyer != null && !string.IsNullOrEmpty(buyer.Email))
        {
            var body = EmailTemplates.AuctionWon(buyer.FullName, tx.AuctionItem.Title, tx.Amount);
            await _emailService.SendEmailAsync(buyer.Email, "🏁 You Won the Auction!", body);
        }

        // 🆕 Dashboard Notifications
        await _notify.CreateAsync(tx.AuctionItem.SellerId,
            "💳 Payment Received",
            $"Payment of ${tx.Amount:F2} received for '{tx.AuctionItem.Title}'.");

        await _notify.CreateAsync(tx.BuyerId!,
            "✅ Payment Successful",
            $"You successfully paid ${tx.Amount:F2} for '{tx.AuctionItem.Title}'.");



        // 🆕 Auto-create shipping if it doesn't exist
        var existingShipping = await _db.Shippings
            .FirstOrDefaultAsync(s => s.TransactionId == tx.Id);

        if (existingShipping == null)
        {
            var shipping = new ShippingModel

            {
                TransactionId = tx.Id,
                ReceiverName = tx.Buyer.FullName,
                Address = "",
                City = "",
                PostalCode = "",
                Phone = "",
                Status = ShippingStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            _db.Shippings.Add(shipping);
        }

        await _db.SaveChangesAsync();

        return Ok(new { message = "Auction marked as paid and shipping created." });
    }




}
