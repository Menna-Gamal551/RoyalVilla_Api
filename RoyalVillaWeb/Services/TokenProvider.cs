using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.IdentityModel.Tokens;
using RoyalVillaWeb.Services.IServices;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace RoyalVillaWeb.Services
{
    public class TokenProvider : ITokenProvider
    {
        private readonly IHttpContextAccessor _httpcontextAccessor;
        public TokenProvider(IHttpContextAccessor httpContextAccessor)
        {
            _httpcontextAccessor = httpContextAccessor;
        }
        public void ClearToken()
        {
            _httpcontextAccessor.HttpContext?.Session.Remove(SD.SessionAccessToken);
            _httpcontextAccessor.HttpContext?.Session.Remove(SD.SessionRefreshToken);
           
        }

        public ClaimsPrincipal? CreatePrincipalFromJWTToken(string token)
        {
            if (string.IsNullOrEmpty(token))
                return null;
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var jwtToken = tokenHandler.ReadJwtToken(token);
                var identity = new ClaimsIdentity(CookieAuthenticationDefaults.AuthenticationScheme);
                var emailClaim = jwtToken.Claims.FirstOrDefault(u => u.Type=="email");
                if (emailClaim!=null)
                {
                    identity.AddClaim(new Claim(ClaimTypes.Name, emailClaim.Value));
                }
                var roleClaim = jwtToken.Claims.FirstOrDefault(u => u.Type=="role");
                if (roleClaim!=null)
                {
                    identity.AddClaim(new Claim(ClaimTypes.Role, roleClaim.Value));
                }
                return new ClaimsPrincipal(identity);
            }
            catch (Exception ex) 
            {
                return null;
            }
        }

        public string? GetAccessToken()
        {

            return _httpcontextAccessor.HttpContext?.Session.GetString(SD.SessionAccessToken);
        }
        public string? GetRefreshToken()
        {

            return _httpcontextAccessor.HttpContext?.Session.GetString(SD.SessionRefreshToken);
        }

        public void SetToken(string accessToken, string refreshToken)
        {
            _httpcontextAccessor.HttpContext?.Session.SetString(SD.SessionAccessToken, accessToken);
            _httpcontextAccessor.HttpContext?.Session.SetString(SD.SessionRefreshToken, refreshToken);
        }
    }
}
