using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using API_aggregation.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace API_aggregation.Tests.Services
{

    public class TokenServiceTests
    {
        private const string SigningKey =
            "Assignment_for_NET_Developer_API_Aggregation";

        private const string Issuer = "API_Aggregation";

        private const string Audience = "API_aggregation";

        private TokenService CreateService()
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:Key"] = SigningKey,
                ["Jwt:Issuer"] = Issuer,
                ["Jwt:Audience"] = Audience,
                ["Jwt:ExpirationMinutes"] = "60"
            };

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            return new TokenService(configuration);
        }

        [Fact]
        public void GenerateToken_ReturnsValidJwt()
        {
            var service = CreateService();

            var result = service.GenerateToken("demo");

            Assert.False(
                string.IsNullOrWhiteSpace(result.AccessToken));

            Assert.Equal("Bearer", result.TokenType);

            var handler = new JwtSecurityTokenHandler();

            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = Issuer,
                ValidAudience = Audience,

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(SigningKey)),

                ValidAlgorithms = new[]
                {
                    SecurityAlgorithms.HmacSha256
                },

                ClockSkew = TimeSpan.Zero
            };

            var principal = handler.ValidateToken(
                result.AccessToken,
                parameters,
                out var validatedToken);

            Assert.NotNull(principal);

            Assert.IsType<JwtSecurityToken>(validatedToken);

            Assert.True(principal.Identity?.IsAuthenticated == true);
        }

        [Fact]
        public void GenerateToken_ContainsCorrectClaims()
        {
            var service = CreateService();

            var result = service.GenerateToken("demo");

            var handler = new JwtSecurityTokenHandler();

            var token = handler.ReadJwtToken(result.AccessToken);

            Assert.Equal(Issuer, token.Issuer);

            Assert.Contains(Audience, token.Audiences);

            Assert.Contains(token.Claims, claim =>
                claim.Type == JwtRegisteredClaimNames.Sub &&
                claim.Value == "demo");

            Assert.Contains(token.Claims, claim =>
                claim.Type == JwtRegisteredClaimNames.UniqueName &&
                claim.Value == "demo");

            Assert.Contains(token.Claims, claim =>
                claim.Type == JwtRegisteredClaimNames.Jti &&
                !string.IsNullOrWhiteSpace(claim.Value));
        }

        [Fact]
        public void GenerateToken_HasCorrectExpiration()
        {
            var service = CreateService();

            var before = DateTimeOffset.Now;

            var result = service.GenerateToken("demo");

            var after = DateTimeOffset.Now;

            Assert.InRange(result.ExpiresAt, before.AddMinutes(60), after.AddMinutes(60));

            var handler = new JwtSecurityTokenHandler();

            var token = handler.ReadJwtToken(result.AccessToken);

            var difference = result.ExpiresAt.DateTime - token.ValidTo.ToLocalTime(); ;

            Assert.InRange(
                Math.Abs(difference.TotalSeconds),
                0,
                1);
        }


    }
}
