namespace Subscriptions.DTOs
{
    public class SubscriptionResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string Period { get; set; } = string.Empty;

        public DateOnly NextPaymentDate { get; set; }

        public bool IsActive { get; set; }
    }
}
