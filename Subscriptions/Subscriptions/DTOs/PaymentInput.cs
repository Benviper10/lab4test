namespace Subscriptions.DTOs
{
    public class PaymentInput
    {
        public DateOnly? DueDate { get; set; }

        public DateOnly? PaidOn { get; set; }
    }
}
