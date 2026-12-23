namespace Subscriptions.Models
{
    public class Subscription
    {
        public int Id { get; set; } 

        public int UserId { get; set; } //Номер владельца подписки

        public string Name { get; set; } = string.Empty; //	Название, например «Музыка»

        public string Category { get; set; } = "other"; //entertainment, education или other

        public decimal Amount { get; set; } //	Стоимость в рублях

        public string Period { get; set; } = "monthly"; //monthly — месяц, yearly — год

        public DateOnly NextPaymentDate { get; set; } //	Дату следующей оплаты

        public bool IsActive { get; set; } = true; // 	Действует ли подписка
    }
}
