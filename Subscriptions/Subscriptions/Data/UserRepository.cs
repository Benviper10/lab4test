using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Subscriptions.Models;
using Subscriptions.Services;

namespace Subscriptions.Data
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _db;

        public UserRepository(AppDbContext db)
        {
            _db = db;
        }

        public Task<User?> FindByEmailAsync(string email)
        {
            return _db.Users.SingleOrDefaultAsync(x => x.Email == email);
        }

        public async Task AddAsync(User user)
        {
            _db.Users.Add(user);

            try
            {
                await _db.SaveChangesAsync(); //сохраняет изменения в базе. Обработка ошибки уникальности нужна на случай, если два запроса одновременно попытаются зарегистрировать одинаковый email.
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is SqliteException sqlite
                      && sqlite.SqliteExtendedErrorCode == 2067)
            {
                _db.Entry(user).State = EntityState.Detached;

                throw new ServiceException(
                    409,
                    "Пользователь с таким email уже существует.");
            }
        }
    }
}
