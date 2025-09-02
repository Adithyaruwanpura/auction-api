namespace AuctionApi.DTOs;

public record CreateAuctionRequest(string Title, string Description, decimal StartingPrice, DateTime StartTime, DateTime EndTime);
public record UpdateAuctionRequest(string? Title, string? Description, DateTime? EndTime);
public record AuctionItemDto(int Id, string Title, string Description, decimal CurrentPrice, DateTime StartTime, DateTime EndTime, string SellerId, string SellerName, bool IsClosed);
