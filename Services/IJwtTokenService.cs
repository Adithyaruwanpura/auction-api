using AuctionApi.Models;

namespace AuctionApi.Services;

public interface IJwtTokenService
{
    (string token, DateTime expiresAt) GenerateToken(ApplicationUser user, IList<string> roles);
}