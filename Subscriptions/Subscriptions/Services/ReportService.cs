using Subscriptions.Data;
using Subscriptions.DTOs;

namespace Subscriptions.Services
{
    public class ReportService
    {
        private readonly IReportRepository _reports;
        private readonly TimeProvider _timeProvider;

        public ReportService(
            IReportRepository reports,
            TimeProvider timeProvider)
        {
            _reports = reports;
            _timeProvider = timeProvider;
        }

        public async Task<ExpenseReportResponse> GetExpensesAsync(
            int userId,
            DateOnly? from,
            DateOnly? to)
        {
            if (from is not DateOnly start
                || to is not DateOnly end)
            {
                throw new ServiceException(
                    400,
                    "Укажите даты from и to.");
            }

            if (start > end)
            {
                throw new ServiceException(
                    400,
                    "Дата начала не может быть позже даты окончания.");
            }

            var today = DateOnly.FromDateTime(
                _timeProvider.GetUtcNow().UtcDateTime);

            if (end > today)
            {
                throw new ServiceException(
                    400,
                    "Дата окончания не может быть в будущем.");
            }

            var payments = await _reports.GetPaymentsAsync(
                userId,
                start,
                end);

            var categories = new[]
            {
            "entertainment",
            "education",
            "other"
        };

            var byCategory = categories
                .Select(category => new CategoryExpenseResponse
                {
                    Category = category,

                    Amount = payments
                        .Where(x => x.Category == category)
                        .Sum(x => x.Amount)
                })
                .ToList();

            return new ExpenseReportResponse
            {
                From = start,
                To = end,
                Total = payments.Sum(x => x.Amount),
                ByCategory = byCategory
            };
        }
    }
}
