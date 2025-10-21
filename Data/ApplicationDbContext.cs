using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AuctionApi.Models;

namespace AuctionApi.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<AuctionItem> AuctionItems { get; set; } = default!;
    public DbSet<Bid> Bids { get; set; } = default!;
    public DbSet<Transaction> Transactions { get; set; } = default!;
    public DbSet<Shipping> Shippings { get; set; } = default!;

    public DbSet<Notification> Notifications { get; set; }

    public DbSet<Message> Messages { get; set; }

    public DbSet<Review> Reviews { get; set; }



    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AuctionItem>(e =>
        {
            e.Property(p => p.StartingPrice).HasColumnType("decimal(18,2)");
            e.Property(p => p.CurrentPrice).HasColumnType("decimal(18,2)");
            e.Property(p => p.WinningBidAmount).HasColumnType("decimal(18,2)");

            e.HasOne(p => p.Seller)
                .WithMany()
                .HasForeignKey(p => p.SellerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Winner is optional; reference to ApplicationUser
            e.HasOne(p => p.Winner)
                .WithMany()
                .HasForeignKey(p => p.WinnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Bid>(e =>
        {
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.HasOne(b => b.AuctionItem)
                .WithMany(a => a.Bids)
                .HasForeignKey(b => b.AuctionItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(b => b.Bidder)
                .WithMany()
                .HasForeignKey(b => b.BidderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Transaction>(e =>
        {
            e.Property(t => t.Amount).HasColumnType("decimal(18,2)");
            e.Property(t => t.PlatformFee).HasColumnType("decimal(18,2)");   
            e.Property(t => t.SellerPayout).HasColumnType("decimal(18,2)");
            e.HasOne(t => t.AuctionItem)
                .WithMany()
                .HasForeignKey(t => t.AuctionItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.Buyer)
                .WithMany()
                .HasForeignKey(t => t.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Shipping>(e =>
        {
            e.HasOne(s => s.Transaction)
             .WithOne()
             .HasForeignKey<Shipping>(s => s.TransactionId)
             .OnDelete(DeleteBehavior.Cascade);
        });


        // ✅ Prevent multiple cascade delete paths
        builder.Entity<Message>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Message>()
            .HasOne(m => m.Receiver)
            .WithMany()
            .HasForeignKey(m => m.ReceiverId)
            .OnDelete(DeleteBehavior.Restrict);

     builder.Entity<Review>()
    .HasOne(r => r.Reviewer)
    .WithMany()
    .HasForeignKey(r => r.ReviewerId)
    .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Review>()
            .HasOne(r => r.Seller)
            .WithMany()
            .HasForeignKey(r => r.SellerId)
            .OnDelete(DeleteBehavior.Restrict);


    }


}
