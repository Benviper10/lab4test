using Subscriptions.Models;

namespace Subscriptions.Data
{
    public interface ISubscriptionRepository
    {
        Task<List<Subscription>> GetByUserAsync(int userId);

        Task<Subscription?> FindAsync(int id, int userId);

        Task AddAsync(Subscription subscription);

        Task SaveAsync();
    }
}
