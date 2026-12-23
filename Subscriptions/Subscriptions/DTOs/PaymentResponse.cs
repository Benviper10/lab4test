namespace Subscriptions.DTOs
{
    public class PaymentResponse
    {
        public int Id { get; set; }

        public int SubscriptionId { get; set; }

        public DateOnly DueDate { get; set; }

        public DateOnly PaidOn { get; set; }

        public decimal Amount { get; set; }

        public string Category { get; set; } = string.Empty;
    }
}
