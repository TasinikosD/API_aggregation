using API_aggregation.DTOs;
using API_aggregation.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API_aggregation.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly ITokenService _tokenService;
        private readonly IConfiguration _configuration;

        public AuthController(ITokenService tokenService, IConfiguration configuration)
        {
            _tokenService = tokenService;
            _configuration = configuration;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            var username = _configuration["Authentication:Username"];
            var password = _configuration["Authentication:Password"];

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                return StatusCode(503, new
                {
                    message = "Authentication is not configured."
                });
            }

            if (request.Username != username || request.Password != password)
            {
                return Unauthorized(new
                {
                    message = "Invalid username or password."
                });
            }

            var response = _tokenService.GenerateToken(request.Username);

            return Ok(response);
        }
    }
}
