using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace API_aggregation.Services
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _configuration;

        public TokenService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public LoginResponse GenerateToken(string username)
        {
            var jwtSettings = _configuration.GetSection("Jwt");

            var key = jwtSettings["Key"]
                ?? throw new InvalidOperationException(
                    "JWT signing key is not configured.");

            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];

            if (string.IsNullOrWhiteSpace(issuer) ||
                string.IsNullOrWhiteSpace(audience))
            {
                throw new InvalidOperationException(
                    "JWT issuer or audience is not configured.");
            }

            var expirationMinutes =
                jwtSettings.GetValue<int>("ExpirationMinutes");

            if (expirationMinutes <= 0)
                throw new InvalidOperationException(
                    "JWT expiration must be greater than zero.");

            var keyBytes = Encoding.UTF8.GetBytes(key);

            if (keyBytes.Length < 32)
                throw new InvalidOperationException(
                    "JWT signing key must be at least 32 bytes.");

            var securityKey = new SymmetricSecurityKey(keyBytes);

            var credentials = new SigningCredentials(
                securityKey,
                SecurityAlgorithms.HmacSha256);

            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.AddMinutes(expirationMinutes);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, username),
                new Claim(JwtRegisteredClaimNames.UniqueName, username),
                new Claim(JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: now.UtcDateTime,
                expires: expiresAt.UtcDateTime,
                signingCredentials: credentials);

            var tokenString =
                new JwtSecurityTokenHandler().WriteToken(token);

            return new LoginResponse
            {
                AccessToken = tokenString,
                TokenType = "Bearer",
                ExpiresAt = expiresAt
            };
        }
    }
}
