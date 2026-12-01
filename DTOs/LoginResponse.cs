namespace API_aggregation.DTOs
{
    public class LoginResponse
    {
        public string AccessToken { get; set; }

        public string TokenType { get; set; } = "Bearer";

        public DateTimeOffset ExpiresAt { get; set; }
    }
}
