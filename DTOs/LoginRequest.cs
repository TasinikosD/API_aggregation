using System.ComponentModel.DataAnnotations;

namespace API_aggregation.DTOs
{
    public class LoginRequest
    {
        [Required]
        public string Username { get; set; }

        [Required]
        public string Password { get; set; }
    }
}
