using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Identity.Client;
using Microsoft.IdentityModel.Tokens;
using RoyalVilla_Api.Data;
using RoyalVilla_Api.Models;
using RoyalVilla_Api.Services.IServices;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace RoyalVilla_Api.Services
{
    public class TokenService :ITokenService
    {
        private readonly IConfiguration _configuration;
        private  readonly AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

       

        public TokenService(IConfiguration configuration ,AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            _configuration = configuration;
            _db = db;
            _userManager = userManager;
        }
        public async Task<string> GeneratejwtTokenAsync(ApplicationUser user)
        {
          
                var key = Encoding.ASCII.GetBytes(_configuration.GetSection("jwtsettings")["secret"]);
                var roles = await _userManager.GetRolesAsync(user);
                var tokenDiscriptor = new SecurityTokenDescriptor
                {
                    Subject=new ClaimsIdentity(new[]
                    {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, roles.FirstOrDefault()),
                    new Claim(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString())
                }), 
                    Expires = DateTime.UtcNow.AddMinutes(2),
                    SigningCredentials=new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                };
                var tokenHandler = new JwtSecurityTokenHandler();
                var token = tokenHandler.CreateToken(tokenDiscriptor);
                return tokenHandler.WriteToken(token);
            
        }

        public async Task<string>GenerateRefreshTokenAsync()
        {
            var randomNumber = new byte[64];
           using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            var refreshToken = Convert.ToBase64String(randomNumber);
            var exist = await _db.RefreshTokens.AnyAsync(u => u.RefreshTokenValue==refreshToken);
            if(exist)
            { return await GenerateRefreshTokenAsync(); }
            return refreshToken;
            
        }

        public async Task<bool> RevokeRefreshTokenAsync( string refreshTokenId)
        {
            var refreshToken = await _db.RefreshTokens.FirstOrDefaultAsync(u => u.RefreshTokenValue==refreshTokenId);
            if (refreshToken==null)
                return false;
             
            refreshToken.IsValid = false;
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task SaveRefreshTokenAsync(string userId, string jwtTokenId, string refreshToken, DateTime expiresAt)
        {
            var refrshTokenEntity = new RefreshToken
            {
                RefreshTokenValue=refreshToken,
                ExpiresAt=expiresAt,
                IsValid=true,
                JwtTokenId=jwtTokenId,
                UserId=userId
            };
            await _db.RefreshTokens.AddAsync(refrshTokenEntity);
            await _db.SaveChangesAsync();
        }

       public async Task<(bool IsValid, string? UserId, string? TokenFamilyId, bool TokenReused)> ValidateRefreshTokenAsync(string refreshToken)
        {
            var storedToken = await _db.RefreshTokens.FirstOrDefaultAsync(u=>u.RefreshTokenValue==refreshToken);
            if(storedToken==null)
            { return (false,null,null,false); }
            if(!storedToken.IsValid)
            {
                var tokenFamily = await _db.RefreshTokens.Where(u => u.JwtTokenId==storedToken.JwtTokenId&&u.UserId==storedToken.UserId).ToListAsync();
                if (tokenFamily.Any())
                {
                    foreach(var token in tokenFamily)
                    {
                        token.IsValid = false;
                    }
                }
                await _db.SaveChangesAsync();
                return (false, storedToken.UserId, storedToken.JwtTokenId, true);
            }
            if (storedToken.ExpiresAt<DateTime.UtcNow)
            {
                return (false, storedToken.UserId, storedToken.JwtTokenId, false);
            }

            return (true, storedToken.UserId, storedToken.JwtTokenId, false);

        }
    }
}
