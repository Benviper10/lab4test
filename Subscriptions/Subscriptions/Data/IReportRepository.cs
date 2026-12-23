using Subscriptions.Models;

namespace Subscriptions.Data
{
    public interface IReportRepository
    {
        Task<List<Payment>> GetPaymentsAsync(
            int userId,
            DateOnly from,
            DateOnly to);
    }
}
