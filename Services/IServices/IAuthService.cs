using RoyalVillaDTO;

namespace RoyalVilla_Api.Services.IServices
{
    public interface IAuthService
    {
        Task<UserDTO?> RegisterAsync(RegisterationRequestDTO registerationRequestDTO);
        Task<TokenDTO?> LoginAsync(LoginRequestDTO loginRequestDTO);
        Task<bool> isEmailExsitAsync(string email);
        Task<TokenDTO?> RefreshAccessTokenAsync(RefreshTokenRequestDTO refreshTokenRequestDTO);


    }
}
