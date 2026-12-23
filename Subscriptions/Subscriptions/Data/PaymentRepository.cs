using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Subscriptions.Models;
using Subscriptions.Services;

namespace Subscriptions.Data
{
    public class PaymentRepository : IPaymentRepository
    {
        private readonly AppDbContext _db;

        public PaymentRepository(AppDbContext db)
        {
            _db = db;
        }

        public Task<bool> ExistsAsync(
            int subscriptionId,
            DateOnly dueDate)
        {
            return _db.Payments.AnyAsync(
                x => x.SubscriptionId == subscriptionId
                     && x.DueDate == dueDate);
        }

        public Task<List<Payment>> GetBySubscriptionAsync(
            int subscriptionId)
        {
            return _db.Payments
                .AsNoTracking()
                .Where(x => x.SubscriptionId == subscriptionId)
                .OrderBy(x => x.Id)
                .ToListAsync();
        }

        public async Task AddAndAdvanceAsync(
            Payment payment,
            Subscription subscription,
            DateOnly nextPaymentDate)
        {
            subscription.NextPaymentDate = nextPaymentDate;
            _db.Payments.Add(payment);

            try
            {
                await _db.SaveChangesAsync(); //сохраняет оба изменения. EF Core выполняет такие изменения в транзакции: при ошибке частичная запись не сохраняется
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ServiceException(
                    409,
                    "Подписка уже изменена другим запросом. "
                    + "Обновите список и повторите операцию.");
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqliteException sqlite
                      && sqlite.SqliteExtendedErrorCode == 2067)
            {
                throw new ServiceException(
                    409,
                    "Этот период подписки уже оплачен.");
            }
        }
    }
}
