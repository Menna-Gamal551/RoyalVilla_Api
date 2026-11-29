using RoyalVillaDTO;
using RoyalVillaWeb.Models;
using RoyalVillaWeb.Services.IServices;
using System.Text.Json;
using System.Net.Http.Headers;
using AutoMapper.Internal;
using System.Net;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;

namespace RoyalVillaWeb.Services
{
    public class BaseService : IBaseService
    {
        private readonly IHttpClientFactory _httpClient;
        private readonly IHttpContextAccessor _httpcontextAccessor;
        private readonly ITokenProvider _tokenProvider;
        private const string RefreshingTokenKey = "_RefreshingToken";
        public ApiResponse<object> ResponseModel { get; set; }
        private readonly static JsonSerializerOptions jsonSerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true,
        };
        public BaseService(IHttpClientFactory httpClient, ITokenProvider tokenProvider, IHttpContextAccessor httpContextAccessor)
        {
            this.ResponseModel = new();
            _httpClient = httpClient;
            _tokenProvider=tokenProvider;
            _httpcontextAccessor = httpContextAccessor;
        }

        private bool IsRefreshingToken
        {
            get => _httpcontextAccessor.HttpContext?.Session.GetString(RefreshingTokenKey)=="true";
            set
            {
                if(value)
                {
                    _httpcontextAccessor.HttpContext?.Session.SetString(RefreshingTokenKey, "true");

                }
                else 
                {
                    _httpcontextAccessor.HttpContext?.Session.Remove(RefreshingTokenKey);

                }
            }
           
        }
    
        public async Task<T?> SendAsync<T>(ApiRequest apiRequest, bool withBearer = true)
        {
            try
            {
                var client = _httpClient.CreateClient("RoyalVillaApi");
                var message = CreateRequestMessage(apiRequest, withBearer);
                var apiResponse = await client.SendAsync(message);

                if(apiResponse.StatusCode==HttpStatusCode.Unauthorized&&withBearer&&!IsRefreshingToken)
                {
                    Console.WriteLine("Recevied 401 unauthorized- attempting token refresh");
                    var refresh = await RefreshAccessTokenAsync();
                    if(refresh)
                    {
                        var retrymessage = CreateRequestMessage(apiRequest, withBearer);
                         apiResponse = await client.SendAsync(retrymessage);
                        
                    }
                    else
                    {
                        _tokenProvider.ClearToken();
                        await _httpcontextAccessor.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        _httpcontextAccessor.HttpContext?.Response.Redirect("/auth/Login");
                        return default;
                    }
                }
                return await apiResponse.Content.ReadFromJsonAsync<T>(jsonSerializerOptions);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"unexpected error : {ex.Message}");
                return default;
            }
        }
        private async Task<bool>RefreshAccessTokenAsync()
        {
            try
            {
                if(IsRefreshingToken)
                {
                    await Task.Delay(1000);
                    var accessToken=_tokenProvider.GetRefreshToken();
                    if (accessToken != null)
                    {
                        return true;
                    }
                    return false;
                }
                IsRefreshingToken=true;

                 var refreshToken = new RefreshTokenRequestDTO
                { 
                refreshToken=_tokenProvider.GetRefreshToken(),
                };
                var client = _httpClient.CreateClient("RoyalVillaApi");
                var apiRequest = new ApiRequest
                { 
                ApiType=SD.ApiType.POST,
                Data=refreshToken,
                Url="/api/auth/Refresh-Token"
                };
                var message= CreateRequestMessage(apiRequest,withBearer: false);
                var response = await client.SendAsync(message);
                if (response.IsSuccessStatusCode)
                { 
                var result=await response.Content.ReadFromJsonAsync<ApiResponse<TokenDTO>>();
                    if(result?.Success==true &&result.Data!=null&&!string.IsNullOrEmpty(result.Data.AccessToken)&&!string.IsNullOrEmpty(result.Data.RefreshToken))
                    {
                        _tokenProvider.SetToken(result.Data.AccessToken,result.Data.RefreshToken);
                        return true;
                    }

                }
                _tokenProvider.ClearToken();
                return false;
            }
            catch(Exception ex)
            {
                Console.WriteLine($"X token refresh error { ex.Message}");
                Console.WriteLine($"Stack trace : { ex.StackTrace}");
                _tokenProvider.ClearToken();
                return false;
            }
            finally
            {
                IsRefreshingToken = false;
            }
        }
        private  HttpRequestMessage CreateRequestMessage(ApiRequest apiRequest, bool withBearer)
            {
            var message = new HttpRequestMessage
            {
                RequestUri=new Uri(apiRequest.Url, UriKind.Relative),
                Method=GetHttpMethod(apiRequest.ApiType),
            };

                var token = _tokenProvider.GetAccessToken();
              
                if (withBearer&&!string.IsNullOrEmpty(token)) 
                {
                    message.Headers.Authorization=new AuthenticationHeaderValue("Bearer", token);
                }

                if (apiRequest.Data!=null)
                {
                    if (apiRequest.Data is MultipartFormDataContent multipart)
                    {
                        message.Content=multipart;
                    }
                    else
                    {
                        message.Content=JsonContent.Create(apiRequest.Data, options: jsonSerializerOptions);
                    }
                   
                }
                return message;
            }
        private static HttpMethod GetHttpMethod(SD.ApiType apiType)
        {
            return apiType switch
            {
                SD.ApiType.POST => HttpMethod.Post,
                SD.ApiType.PUT => HttpMethod.Put,
                SD.ApiType.DELETE => HttpMethod.Delete,
                _ => HttpMethod.Get
            };
        }
    }
}
