using API_aggregation.DTOs;

namespace API_aggregation.Interfaces
{
    public interface ITokenService
    {
        LoginResponse GenerateToken(string username);
    }
}
