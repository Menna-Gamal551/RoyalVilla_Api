using RoyalVillaDTO;
using RoyalVillaWeb.Services.IServices;

namespace RoyalVillaWeb.Services
{
    public class AuthService : BaseService, IAuthService
    {
        private const string APIEndPoint = "api/auth";

        public AuthService(IHttpClientFactory httpClient,ITokenProvider tokenProvider,IHttpContextAccessor httpContextAccessor):base(httpClient, tokenProvider, httpContextAccessor) { }
       
        public  Task<T?> LoginAsync<T>(LoginRequestDTO loginRequestDTO)
        {
            return  SendAsync<T>(new() {Url=$"{APIEndPoint}/Login",Data=loginRequestDTO,ApiType=SD.ApiType.POST },withBearer:false);
        }

        public Task<T?> RegisterAsync<T>(RegisterationRequestDTO registerationRequestDTO)
        {
            return SendAsync<T>(new()  { Url=$"{APIEndPoint}/Register", Data=registerationRequestDTO, ApiType=SD.ApiType.POST }, withBearer: false);
        }

       public Task<T?> RefreshTokenAsync<T>(RefreshTokenRequestDTO refreshTokenRequestDTO) 
        {
            return SendAsync<T>(new() { Url=$"{APIEndPoint}/Refresh-Token", Data=refreshTokenRequestDTO, ApiType=SD.ApiType.POST }, withBearer: false);
        }
    }
}
