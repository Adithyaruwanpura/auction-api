using AuctionApi.Data;
using AuctionApi.DTOs;
using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AuctionApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReviewsController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        [HttpPost]
        [Authorize(Roles = "Bidder")]
        public async Task<IActionResult> CreateReview([FromBody] ReviewDto dto)
        {
            var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // Check if already reviewed
            bool already = await _db.Reviews.AnyAsync(r =>
                r.ReviewerId == reviewerId && r.SellerId == dto.SellerId);

            if (already)
                return BadRequest(new { error = "You have already reviewed this seller." });

            var review = new Review
            {
                ReviewerId = reviewerId,
                SellerId = dto.SellerId,
                Rating = dto.Rating,
                Comment = dto.Comment
            };

            _db.Reviews.Add(review);
            await _db.SaveChangesAsync();

            return Ok(new { message = "Review added successfully!" });
        }


        // ✅ Get reviews for a seller
        [HttpGet("seller/{sellerId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSellerReviews(string sellerId)
        {
            var reviews = await _db.Reviews
                .Where(r => r.SellerId == sellerId)
                .Include(r => r.Reviewer)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            var avgRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0;

            return Ok(new
            {
                averageRating = avgRating,
                count = reviews.Count,
                reviews = reviews.Select(r => new
                {
                    r.Id,
                    r.Rating,
                    r.Comment,
                    Reviewer = r.Reviewer?.FullName,
                    r.CreatedAt
                })
            });
        }
    }
}
