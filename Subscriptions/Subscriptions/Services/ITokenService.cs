using Subscriptions.DTOs;
using Subscriptions.Models;

namespace Subscriptions.Services
{
    public interface ITokenService
    {
        LoginResponse CreateToken(User user);
    }
}
