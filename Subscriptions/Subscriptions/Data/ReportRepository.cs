using Microsoft.EntityFrameworkCore;
using Subscriptions.Models;

namespace Subscriptions.Data
{
    public class ReportRepository : IReportRepository
    {
        private readonly AppDbContext _db;

        public ReportRepository(AppDbContext db)
        {
            _db = db;
        }

        public Task<List<Payment>> GetPaymentsAsync(
            int userId,
            DateOnly fromDate,
            DateOnly toDate)
        {
            var query =
                from payment in _db.Payments.AsNoTracking()
                join subscription in _db.Subscriptions
                    on payment.SubscriptionId equals subscription.Id
                where subscription.UserId == userId
                      && payment.PaidOn >= fromDate
                      && payment.PaidOn <= toDate
                select payment;

            return query.ToListAsync();
        }
    }
}
