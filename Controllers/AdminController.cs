using AuctionApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AuctionApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")] // Only Admins can access
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AdminController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    //  Get all users with their roles
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<object>>> GetUsers(CancellationToken ct)
    {
        var users = await _userManager.Users.ToListAsync(ct);
        var result = new List<object>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new
            {
                user.Id,
                user.FullName,
                user.Email,
                Roles = roles
            });
        }

        return Ok(result);
    }

    //  Assign role to a user
    [HttpPost("users/{userId}/roles/{role}")]
    public async Task<ActionResult<object>> AssignRole(string userId, string role)
    {
        role = role.Trim();
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return NotFound("User not found");

        if (!await _roleManager.RoleExistsAsync(role))
            return BadRequest($"Invalid role: {role}");

        var result = await _userManager.AddToRoleAsync(user, role);
        if (!result.Succeeded) return BadRequest(result.Errors);

        return Ok(new { message = $"Role '{role}' assigned to {user.Email}" });
    }

    //  Remove role from a user
    [HttpDelete("users/{userId}/roles/{role}")]
    public async Task<ActionResult<object>> RemoveRole(string userId, string role)
    {
        role = role.Trim();
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return NotFound("User not found");

        if (!await _roleManager.RoleExistsAsync(role))
            return BadRequest($"Invalid role: {role}");

        var result = await _userManager.RemoveFromRoleAsync(user, role);
        if (!result.Succeeded) return BadRequest(result.Errors);

        return Ok(new { message = $"Role '{role}' removed from {user.Email}" });
    }

    //  Deactivate (lock) a user account
    [HttpPost("users/{userId}/deactivate")]
    public async Task<ActionResult<object>> DeactivateUser(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return NotFound("User not found");

        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        await _userManager.UpdateAsync(user);

        return Ok(new { message = $"User {user.Email} deactivated" });
    }

    //  Reactivate (unlock) a user account
    [HttpPost("users/{userId}/activate")]
    public async Task<ActionResult<object>> ActivateUser(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return NotFound("User not found");

        user.LockoutEnd = null;
        await _userManager.UpdateAsync(user);

        return Ok(new { message = $"User {user.Email} activated" });
    }
}
