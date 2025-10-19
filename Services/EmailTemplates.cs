namespace AuctionApi.Services
{
    public static class EmailTemplates
    {
        public static string NewBidToSeller(string sellerName, string itemTitle, decimal amount)
        {
            return $@"
                <h2>🕑 New bid placed</h2>
                <p>Hi {sellerName},</p>
                <p>A new bid of <strong>${amount:F2}</strong> was placed on your item <strong>{itemTitle}</strong>.</p>
                <p>Login to view more details.</p>
                <p>– Auction System</p>";
        }

        public static string AuctionWon(string bidderName, string itemTitle, decimal amount)
        {
            return $@"
                <h2>🏁 You won the auction!</h2>
                <p>Hi {bidderName},</p>
                <p>Congratulations! You won <strong>{itemTitle}</strong> for <strong>${amount:F2}</strong>.</p>
                <p>Go to your dashboard to make payment.</p>";
        }

        public static string PaymentReceivedForSeller(string sellerName, string itemTitle, decimal amount)
        {
            return $@"
                <h2>💳 Payment received</h2>
                <p>Hi {sellerName},</p>
                <p>A payment of <strong>${amount:F2}</strong> has been received for your item <strong>{itemTitle}</strong>.</p>
                <p>Prepare the item for shipping.</p>";
        }

        public static string ShipmentUpdateForBuyer(string buyerName, string itemTitle, string status, string tracking)
        {
            return $@"
                <h2>🚚 Shipment Update</h2>
                <p>Hi {buyerName},</p>
                <p>Your item <strong>{itemTitle}</strong> is now marked as <strong>{status}</strong>.</p>
                <p>Tracking number: {tracking}</p>";
        }
    }
}
