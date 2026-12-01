using System.IdentityModel.Tokens.Jwt;
using System.Text;
using API_aggregation.Controllers;
using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using API_aggregation.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Moq;

namespace API_aggregation.Tests.Controllers
{
    public class AuthControllerTests
    {
        private readonly Mock<ITokenService> _tokenService = new();

        private AuthController CreateController()
        {
            var settings = new Dictionary<string, string?>
            {
                ["Authentication:Username"] = "demo",
                ["Authentication:Password"] = "demo123!@#"
            };

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            return new AuthController(
                _tokenService.Object,
                configuration);
        }

        [Fact]
        public void Login_WithValidCredentials_ReturnsOk()
        {
            var response = new LoginResponse
            {
                AccessToken = "test-token",
                TokenType = "Bearer",
                ExpiresAt = DateTimeOffset.Now.AddHours(1)
            };

            _tokenService
                .Setup(x => x.GenerateToken("demo"))
                .Returns(response);

            var controller = CreateController();

            var request = new LoginRequest
            {
                Username = "demo",
                Password = "demo123!@#"
            };

            var result = controller.Login(request);

            var okResult = Assert.IsType<OkObjectResult>(result);

            var loginResponse =
                Assert.IsType<LoginResponse>(okResult.Value);

            Assert.Equal("test-token", loginResponse.AccessToken);
            Assert.Equal("Bearer", loginResponse.TokenType);

            _tokenService.Verify(
                x => x.GenerateToken("demo"),
                Times.Once);
        }

        [Fact]
        public void Login_WithInvalidUsername_ReturnsUnauthorized()
        {
            var controller = CreateController();

            var request = new LoginRequest
            {
                Username = "wrong-username",
                Password = "demo123!@#"
            };

            var result = controller.Login(request);

            Assert.IsType<UnauthorizedObjectResult>(result);

            _tokenService.Verify(
                x => x.GenerateToken(It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public void Login_WithInvalidPassword_ReturnsUnauthorized()
        {
            var controller = CreateController();

            var request = new LoginRequest
            {
                Username = "demo",
                Password = "wrong-password"
            };

            var result = controller.Login(request);

            Assert.IsType<UnauthorizedObjectResult>(result);

            _tokenService.Verify(
                x => x.GenerateToken(It.IsAny<string>()),
                Times.Never);
        }

    }


}
