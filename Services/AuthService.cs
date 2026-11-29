using AutoMapper;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using RoyalVilla_Api.Data;
using RoyalVillaDTO;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi.Models;
using Microsoft.VisualBasic;
using RoyalVilla_Api.Services.IServices;
using RoyalVilla_Api.Models;

namespace RoyalVilla_Api.Recervice
{
    public class AuthService : IAuthService
    {
        private AppDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private IMapper _mapper;
        private readonly ITokenService _tokenService;
        public AuthService(AppDbContext db, IMapper mapper, IConfiguration configuration, RoleManager<IdentityRole> roleManager, UserManager<ApplicationUser> userManager, ITokenService tokenService)
        {
            _db = db;
            _mapper =mapper;
            _configuration = configuration;
            _roleManager=roleManager;
            _userManager=userManager;
            _tokenService=tokenService;
        }

        public async Task<bool> isEmailExsitAsync(string email)
        {
            return await _db.ApplicationUsers.AnyAsync(e => e.Email.ToLower()==email.ToLower());

        }

        public async Task<TokenDTO?> LoginAsync(LoginRequestDTO loginRequestDTO)
        {
            try
            {
                var user = await _db.ApplicationUsers.FirstOrDefaultAsync(e => e.Email==loginRequestDTO.Email);
                if (user==null)
                {
                    return null;
                }
                var isValid = await _userManager.CheckPasswordAsync(user, loginRequestDTO.Password);
                if (!isValid)
                {
                    return null;
                }
                var token = await _tokenService.GeneratejwtTokenAsync(user);
                var tokenHandler = new JwtSecurityTokenHandler();
                var jwtToken = tokenHandler.ReadJwtToken(token);
                var jwtTokenId = jwtToken.Claims.FirstOrDefault(c => c.Type==JwtRegisteredClaimNames.Jti).Value;
                var refreshToken = await _tokenService.GenerateRefreshTokenAsync();
                var refreshTokenExpriy = DateTime.UtcNow.AddMinutes(5);
                await _tokenService.SaveRefreshTokenAsync(user.Id, jwtTokenId, refreshToken,refreshTokenExpriy);
                TokenDTO TokenResponseDTo = new TokenDTO
                {
                    AccessToken = token,
                    RefreshToken = refreshToken,
                    ExpiresAt  =jwtToken.ValidTo,
                };


                return TokenResponseDTo;

            }
            catch (Exception ex)
            {

                throw new InvalidOperationException($"Unexpected error occured durin user login", ex);
            }
        }

        public async Task<UserDTO?> RegisterAsync(RegisterationRequestDTO registerationRequestDTO)
        {
            try
            {


                if (await isEmailExsitAsync(registerationRequestDTO.Email))
                {
                    throw new InvalidOperationException($"email with {registerationRequestDTO.Email} is already exsit!");
                }
                ApplicationUser user = new()
                {
                    Name = registerationRequestDTO.Name,
                    Email = registerationRequestDTO.Email,
                    NormalizedUserName=registerationRequestDTO.Email.ToUpper(),
                    UserName=registerationRequestDTO.Email,
                    EmailConfirmed=true
                };
                var result = await _userManager.CreateAsync(user, registerationRequestDTO.Password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(" , ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"User registeration failed : {errors}");
                }
                var role = string.IsNullOrEmpty(registerationRequestDTO.Role) ? "Customer" : registerationRequestDTO.Role;
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    await _roleManager.CreateAsync(new IdentityRole(role));
                }
                await _userManager.AddToRoleAsync(user, role);
                var userDto = _mapper.Map<UserDTO>(user);
                userDto.Role= role;
                return userDto;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Unexpected error occured durin user registeration", ex);
            }

        }
        public async Task<TokenDTO?> RefreshAccessTokenAsync(RefreshTokenRequestDTO refreshTokenRequestDTO)
        {
            try
            {
                if(string.IsNullOrEmpty(refreshTokenRequestDTO.refreshToken))
                        { return null; }
                var (IsValid, UserId, TokenFamilyId, TokenReused)=await _tokenService.ValidateRefreshTokenAsync(refreshTokenRequestDTO.refreshToken);
                if(TokenReused)
                { return null; }
                if(!IsValid||string.IsNullOrEmpty(UserId)||string.IsNullOrEmpty(TokenFamilyId))
                { return null; }
                var user = await _db.ApplicationUsers.FindAsync(UserId);
                if (user == null) { return null; }

                await _tokenService.RevokeRefreshTokenAsync(refreshTokenRequestDTO.refreshToken);

                var token = await _tokenService.GeneratejwtTokenAsync(user);
                var tokenHandler = new JwtSecurityTokenHandler();
                var jwtToken = tokenHandler.ReadJwtToken(token);
                var refreshToken = await _tokenService.GenerateRefreshTokenAsync();
                var refreshTokenExpriy = DateTime.UtcNow.AddMinutes(5);
                await _tokenService.SaveRefreshTokenAsync(user.Id,TokenFamilyId , refreshToken, refreshTokenExpriy);
                TokenDTO TokenResponseDTo = new TokenDTO
                {
                    AccessToken = token,
                    RefreshToken = refreshToken,
                    ExpiresAt  =jwtToken.ValidTo,
                };


                return TokenResponseDTo;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Unexpected error occured durin  refresh token", ex);
            }

        }


    }
}
 