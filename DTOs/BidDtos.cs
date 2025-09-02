namespace AuctionApi.DTOs;

public record PlaceBidRequest(decimal Amount);
public record BidDto(int Id, decimal Amount, DateTime Time, string BidderId, string BidderName);
