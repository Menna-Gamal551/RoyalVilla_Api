using RoyalVilla_Api.Models;

namespace RoyalVilla_Api.Services.IServices
{
    public interface ITokenService
    {
        Task<string> GeneratejwtTokenAsync(ApplicationUser user);
        Task<string> GenerateRefreshTokenAsync();
        Task SaveRefreshTokenAsync(string userId, string jwtTokenId, string refreshToken,DateTime expiresAt);
        Task <bool>RevokeRefreshTokenAsync(string refreshTokenId);
        Task <(bool IsValid,string? UserId,string ?TokenFamilyId,bool TokenReused)>ValidateRefreshTokenAsync(string refreshToken);
    }
}
