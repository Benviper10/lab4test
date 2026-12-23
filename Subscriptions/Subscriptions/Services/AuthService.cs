using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Subscriptions.Data;
using Subscriptions.DTOs;
using Subscriptions.Models;

namespace Subscriptions.Services
{
    public class AuthService
    {
        private readonly IUserRepository _users;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ITokenService _tokenService;

        public AuthService(
            IUserRepository users,
            IPasswordHasher<User> passwordHasher,
            ITokenService tokenService)
        {
            _users = users;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
        }

        public async Task<UserResponse> RegisterAsync(
            RegisterRequest request)
        {
            var email = (request.Email ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(email)
                || email.Length > 254
                || !new EmailAddressAttribute().IsValid(email))
            {
                throw new ServiceException(
                    400,
                    "Укажите корректный email длиной не более 254 символов.");
            }

            if (request.Password is null
                || request.Password.Length < 8
                || request.Password.Length > 128)
            {
                throw new ServiceException(
                    400,
                    "Пароль должен содержать от 8 до 128 символов.");
            }

            var existingUser = await _users.FindByEmailAsync(email);

            if (existingUser is not null)
            {
                throw new ServiceException(
                    409,
                    "Пользователь с таким email уже существует.");
            }

            var user = new User
            {
                Email = email
            };

            user.PasswordHash = _passwordHasher.HashPassword(
                user,
                request.Password);

            await _users.AddAsync(user);

            return new UserResponse
            {
                Id = user.Id,
                Email = user.Email
            };
        }

        public async Task<LoginResponse> LoginAsync(
            LoginRequest request)
        {
            var email = (request.Email ?? string.Empty)
                .Trim()
                .ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(email)
                || email.Length > 254
                || request.Password is null
                || request.Password.Length < 8
                || request.Password.Length > 128)
            {
                throw new ServiceException(
                    401,
                    "Неверный email или пароль.");
            }

            var user = await _users.FindByEmailAsync(email);

            if (user is null)
            {
                throw new ServiceException(
                    401,
                    "Неверный email или пароль.");
            }

            var verification = _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password);

            if (verification == PasswordVerificationResult.Failed)
            {
                throw new ServiceException(
                    401,
                    "Неверный email или пароль.");
            }

            return _tokenService.CreateToken(user);
        }
    }
}
