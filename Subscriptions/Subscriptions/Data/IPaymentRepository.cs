using Subscriptions.Models;

namespace Subscriptions.Data
{
    public interface IPaymentRepository
    {
        Task<bool> ExistsAsync(
            int subscriptionId,
            DateOnly dueDate);

        Task<List<Payment>> GetBySubscriptionAsync(
            int subscriptionId);

        Task AddAndAdvanceAsync(
            Payment payment,
            Subscription subscription,
            DateOnly nextPaymentDate);
    }
}
