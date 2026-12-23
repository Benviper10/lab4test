using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Subscriptions.DTOs;
using Subscriptions.Models;

namespace Subscriptions.Services
{
    public class JwtTokenService : ITokenService
    {
        public const string Issuer = "Subscriptions";
        public const string Audience = "SubscriptionsClient";

        private readonly SymmetricSecurityKey _key;
        private readonly TimeProvider _timeProvider;

        public JwtTokenService(
            SymmetricSecurityKey key,
            TimeProvider timeProvider)
        {
            _key = key;
            _timeProvider = timeProvider;
        }

        public LoginResponse CreateToken(User user)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;

            var claims = new[]
            {
            new Claim(
                JwtRegisteredClaimNames.Sub,
                user.Id.ToString(CultureInfo.InvariantCulture)),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        };

            var credentials = new SigningCredentials(
                _key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: Issuer,
                audience: Audience,
                claims: claims,
                notBefore: now,
                expires: now.AddHours(1),
                signingCredentials: credentials);

            return new LoginResponse
            {
                AccessToken = new JwtSecurityTokenHandler()
                    .WriteToken(token),

                ExpiresIn = 3600
            };
        }
    }
}
