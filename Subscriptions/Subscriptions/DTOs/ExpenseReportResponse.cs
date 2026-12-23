namespace Subscriptions.DTOs
{

    public class ExpenseReportResponse
    {
        public DateOnly From { get; set; }

        public DateOnly To { get; set; }

        public decimal Total { get; set; }

        public List<CategoryExpenseResponse> ByCategory { get; set; }
            = new();
    }
}
