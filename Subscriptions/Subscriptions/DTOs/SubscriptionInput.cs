namespace Subscriptions.DTOs
{
    //данные для создания и изменения подписки:
    public class SubscriptionInput
    {
        public string Name { get; set; } = string.Empty; // Музыка

        public string Category { get; set; } = string.Empty;//	entertainment, education или other

        public decimal? Amount { get; set; }//	299.00 рублей

        public string Period { get; set; } = string.Empty;//	monthly или yearly

        public DateOnly? NextPaymentDate { get; set; }//	Дата следующей оплаты
    }
}
