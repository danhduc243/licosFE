using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using licos_fe.Auth;
using System.Text.Json;
using System.Net.Http.Json;

namespace licos_fe.Filters;

public class AuthorizeFolderFilter : IAsyncPageFilter
{
    private readonly string[] _requiredRoles;

    public AuthorizeFolderFilter(string[]? requiredRoles = null)
    {
        _requiredRoles = requiredRoles ?? Array.Empty<string>();
    }

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        var httpContext = context.HttpContext;
        
        // 1. Check for valid token
        var token = AccessTokenCookieHelper.GetValidAccessToken(httpContext);

        if (string.IsNullOrEmpty(token))
        {
            // 1.1 Thử dùng Refresh Token để lấy Access Token mới thay vì báo SessionExpired
            if (httpContext.Request.Cookies.TryGetValue("refresh_token", out var refreshToken) && !string.IsNullOrEmpty(refreshToken))
            {
                var factory = httpContext.RequestServices.GetService<IHttpClientFactory>();
                if (factory != null)
                {
                    var client = factory.CreateClient("BackendAPI");
                    try
                    {
                        var res = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });
                        if (res.IsSuccessStatusCode)
                        {
                            var bodyString = await res.Content.ReadAsStringAsync();
                            var data = JsonSerializer.Deserialize<RefreshResponseDto>(bodyString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                            
                            if (data != null && !string.IsNullOrEmpty(data.AccessToken))
                            {
                                httpContext.Response.Cookies.Append(AccessTokenCookieHelper.AccessTokenCookieName, data.AccessToken, new CookieOptions
                                {
                                    HttpOnly = true,
                                    Secure = true,
                                    SameSite = SameSiteMode.Lax,
                                    Expires = data.ExpiresAt
                                });
                                
                                if (!string.IsNullOrEmpty(data.RefreshToken))
                                {
                                    httpContext.Response.Cookies.Append("refresh_token", data.RefreshToken, new CookieOptions
                                    {
                                        HttpOnly = true,
                                        Secure = true,
                                        SameSite = SameSiteMode.Lax,
                                        Expires = DateTime.UtcNow.AddDays(7)
                                    });
                                }
                                
                                // Redirect lại chính trang hiện tại để trình duyệt nạp lại trang với Cookie Access Token mới cập nhật
                                context.Result = new RedirectResult(httpContext.Request.Path + httpContext.Request.QueryString);
                                return;
                            }
                        }
                    }
                    catch 
                    { 
                        // Bỏ qua lỗi, để code tiếp tục chạy và báo SessionExpired
                    }
                }
            }

            // Token is missing or expired, and refresh failed or didn't exist
            context.Result = new RedirectToPageResult("/Auth/Login", new { 
                returnUrl = httpContext.Request.Path,
                error = "SessionExpired"
            });
            return;
        }

        // 2. Check for roles if required
        if (_requiredRoles.Length > 0)
        {
            if (!UserRoleHelper.HasAnyRole(httpContext, _requiredRoles))
            {
                // Valid token but insufficient permissions
                context.Result = new RedirectToPageResult("/Auth/Login", new { 
                    error = "AccessDenied",
                    requiredRoles = string.Join(",", _requiredRoles)
                });
                return;
            }
        }

        await next();
    }

    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
    {
        return Task.CompletedTask;
    }

    private class RefreshResponseDto
    {
        public string AccessToken { get; set; } = "";
        public DateTime ExpiresAt { get; set; }
        public string? RefreshToken { get; set; }
    }
}
