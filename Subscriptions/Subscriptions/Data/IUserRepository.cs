using Subscriptions.Models;

namespace Subscriptions.Data
{
    public interface IUserRepository
    {
        Task<User?> FindByEmailAsync(string email);

        Task AddAsync(User user);
    }
}
