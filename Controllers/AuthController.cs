using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RoyalVillaDTO;
using RoyalVilla_Api.Data;
using Microsoft.IdentityModel.Tokens;
using Asp.Versioning;
using RoyalVilla_Api.Services.IServices;

namespace RoyalVilla_Api.Controllers
{
    [Route("api/auth")]
    [ApiVersionNeutral]
    [ApiController]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        private readonly IAuthService _authService=authService;
       
        [HttpPost("Register")]
        
        [ProducesResponseType(typeof(ApiResponse<UserDTO>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
        
        public async Task <ActionResult<ApiResponse<UserDTO>>> Register( RegisterationRequestDTO registerRequestDTO)
        {
            try 
            {
                if (registerRequestDTO == null)
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Registeration Data is Required"));
                }
                if (await _authService.isEmailExsitAsync(registerRequestDTO.Email))
                {
                    return Conflict(ApiResponse<object>.Conflict($"email with {registerRequestDTO.Email} is already exsit!"));
                }

                var userDTO = await _authService.RegisterAsync(registerRequestDTO);
                if (userDTO==null)
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Registeration Failed"));
                }


                var response = ApiResponse<UserDTO>.CreatedAt("User registered Successfully", userDTO);
                return CreatedAtAction(nameof(Register), response);
            }
            catch (Exception ex)
            {
                var errorresponse = ApiResponse<Object>.Error(500, "An error occured while Registeration  ", ex.Message);

                return StatusCode(500, errorresponse);
            }


        }
        [HttpPost("Login")]
        [ProducesResponseType(typeof(ApiResponse<TokenDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

        public async Task<ActionResult<ApiResponse<TokenDTO>>> Login(LoginRequestDTO loginRequestDTO)
        {
            try
            {
                if (loginRequestDTO == null)
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Login Data is Required"));
                }
                

                var TokenResponse = await _authService.LoginAsync(loginRequestDTO);
                if (TokenResponse==null)
                {
                    return BadRequest(ApiResponse<object>.BadRequest("Login Failed please check your cardentials"));
                }


                var response = ApiResponse<TokenDTO>.Ok("User Login Successfully", TokenResponse);
                return Ok( response);
            }
            catch (Exception ex)
            {
                var errorresponse = ApiResponse<Object>.Error(500, "An error occured while Login  ", ex.Message);

                return StatusCode(500, errorresponse);
            }


        }
        [HttpPost("Refresh-Token")]

        [ProducesResponseType(typeof(ApiResponse<TokenDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

        public async Task<ActionResult<ApiResponse<TokenDTO>>> RefreshAccessToken(RefreshTokenRequestDTO refreshTokenRequestDTO)
        {
            try
            {
                if (refreshTokenRequestDTO == null||string.IsNullOrEmpty(refreshTokenRequestDTO.refreshToken))
                {
                    return BadRequest(ApiResponse<object>.BadRequest("refresh token is Required"));
                }
                var tokenResponse = await _authService.RefreshAccessTokenAsync(refreshTokenRequestDTO);
                 if (tokenResponse==null)
                {
                    var errorResponse= ApiResponse<object>.Error(401,"Invalid or expired refresh token ,all your session have be terminated");
                    return Unauthorized(errorResponse);
                }


                var response = ApiResponse<TokenDTO>.Ok("token refreshed Successfully", tokenResponse);
                return Ok( response);
            }
            catch (Exception ex)
            {
                var errorresponse = ApiResponse<Object>.Error(500, "An error occured while token refresh  ", ex.Message);

                return StatusCode(500, errorresponse);
            }


        }
    }
}
