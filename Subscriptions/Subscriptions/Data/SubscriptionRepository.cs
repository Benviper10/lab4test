using Microsoft.EntityFrameworkCore;
using Subscriptions.Services;
using Subscriptions.Models;

namespace Subscriptions.Data
{
    public class SubscriptionRepository : ISubscriptionRepository
    {
        private readonly AppDbContext _db;

        public SubscriptionRepository(AppDbContext db)
        {
            _db = db;
        }

        public Task<List<Subscription>> GetByUserAsync(int userId)
        {
            return _db.Subscriptions
                .AsNoTracking()
                .Where(x => x.UserId == userId)
                .OrderBy(x => x.Id)
                .ToListAsync();
        }

        public Task<Subscription?> FindAsync(int id, int userId)
        {
            return _db.Subscriptions.SingleOrDefaultAsync(
                x => x.Id == id && x.UserId == userId); //Подписка ищется одновременно по номеру и владельцу. Это защищает от доступа к чужим записям.
        }

        public async Task AddAsync(Subscription subscription)
        {
            _db.Subscriptions.Add(subscription);
            await _db.SaveChangesAsync();
        }

        public async Task SaveAsync()
        {
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ServiceException(
                    409,
                    "Подписка уже изменена другим запросом. "
                    + "Обновите список и повторите операцию.");
            }
        }
    }
}
