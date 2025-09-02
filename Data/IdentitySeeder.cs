using AuctionApi.Models;
using Microsoft.AspNetCore.Identity;

namespace AuctionApi.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var roles = new[] { "Admin", "Seller", "Bidder" };
        var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in roles)
            if (!await roleMgr.RoleExistsAsync(r))
                await roleMgr.CreateAsync(new IdentityRole(r));

        var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var adminEmail = "admin@auction.local";
        var admin = await userMgr.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, FullName = "Admin" };
            await userMgr.CreateAsync(admin, "Admin123!");
            await userMgr.AddToRoleAsync(admin, "Admin");
        }
    }
}
