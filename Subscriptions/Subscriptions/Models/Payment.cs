namespace Subscriptions.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public int SubscriptionId { get; set; } //какую подписку оплатили.

        public DateOnly DueDate { get; set; } //за какую плановую дату внесён платёж.

        public DateOnly PaidOn { get; set; } //когда фактически заплатили.

        public decimal Amount { get; set; } //стоимость и категория на момент оплаты, чтобы последующее

        public string Category { get; set; } = string.Empty; //изменение подписки не меняло старые отчёты.
    }
}
