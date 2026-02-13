using AppsSquareTask.Models;

namespace AppsSquareTask.Services
{
    public interface ITokenService
    {
        Task<string> GenerateAccessToken(ApplicationUser user);
        string GenerateRefreshToken();
        string HashToken(string token);
    }
}
