using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace licos_fe.Pages.Auth;

public class LoginModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(
        IHttpClientFactory httpClientFactory,
        IConfiguration config,
        ILogger<LoginModel> logger)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
        _logger = logger;
    }

    public string GoogleClientId => _config["GoogleAuth:ClientId"] ?? "";
    public string? ErrorMessage { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [TempData]
    public string? PendingMessage { get; set; } 

    public void OnGet() { }

    public async Task<IActionResult> OnPostGoogleAsync([FromForm] string idToken, [FromForm] string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            ErrorMessage = "Token Google bị thiếu. Vui lòng thử lại.";
            return Page();
        }

        var client = _httpClientFactory.CreateClient("BackendAPI");
        HttpResponseMessage res;

        try
        {
            res = await client.PostAsJsonAsync("/api/auth/google", new { idToken, timeZoneId });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Cannot reach Backend API at {BaseAddress}", client.BaseAddress);
            ErrorMessage = $"Không thể kết nối đến máy chủ ({client.BaseAddress}). Vui lòng kiểm tra máy chủ backend.";
            return Page();
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout calling Backend API at {BaseAddress}", client.BaseAddress);
            ErrorMessage = $"Yêu cầu hết thời gian chờ ({client.BaseAddress}). Vui lòng thử lại.";
            return Page();
        }

        var body = await res.Content.ReadAsStringAsync();

        if (!res.IsSuccessStatusCode)
        {
            var msg = TryExtractMessage(body) ?? body;

            if ((res.StatusCode == HttpStatusCode.Forbidden || res.StatusCode == HttpStatusCode.Unauthorized)
                && LooksLikePending(msg))
            {
                PendingMessage = TranslatePendingMessage(msg);
                return Page();
            }

            ErrorMessage = TranslateErrorMessage(msg);
            return Page();
        }

        var data = await res.Content.ReadFromJsonAsync<LoginResponseDto>();
        if (data is null)
        {
            ErrorMessage = "Phản hồi từ máy chủ không hợp lệ. Vui lòng thử lại.";
            return Page();
        }

        // Lưu JWT vào cookie HttpOnly
        Response.Cookies.Append("access_token", data.AccessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Expires = data.ExpiresAt
        });

        Response.Cookies.Append("user_timezone", string.IsNullOrWhiteSpace(data.TimeZoneId) ? "UTC" : data.TimeZoneId, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Expires = data.ExpiresAt
        });
        if (!string.IsNullOrEmpty(data.RefreshToken))
        {
            Response.Cookies.Append("refresh_token", data.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddDays(7)
            });
        }

        if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
        {
            return Redirect(ReturnUrl);
        }

        // Decode JWT để lấy role và redirect
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(data.AccessToken);

        var allRoles = jwt.Claims
            .Where(c => c.Type == "role" || c.Type.EndsWith("/claims/role"))
            .Select(c => c.Value.ToUpperInvariant())
            .ToList();

        var selectedRole = "GUEST";
        var roleOrder = new[] { "MEMBER", "ORGANIZER", "MENTOR", "ADMIN" };
        foreach (var r in roleOrder)
        {
            if (allRoles.Contains(r))
            {
                selectedRole = r;
                break;
            }
        }

        // Đặt cookie để đồng bộ giao diện layout với role được chọn khi đăng nhập
        Response.Cookies.Append("licos_active_role", selectedRole, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Expires = data.ExpiresAt
        });

        if (selectedRole == "MEMBER")
            return RedirectToPage("/V2/Competitions/List");

        if (selectedRole == "ORGANIZER")
            return RedirectToPage("/V2/Organizer/Dashboard");

        if (selectedRole == "MENTOR")
            return RedirectToPage("/V2/Mentor/Dashboard");

        if (selectedRole == "ADMIN")
            return RedirectToPage("/Admin/Dashboard");

        return RedirectToPage("/Homes");
    }

    private static bool LooksLikePending(string msg)
    {
        msg = (msg ?? "").ToLowerInvariant();
        return msg.Contains("pending")
            || msg.Contains("waiting for admin")
            || msg.Contains("approval")
            || msg.Contains("not active")
            || msg.Contains("access request submitted")
            // Vietnamese keywords
            || msg.Contains("yêu cầu truy cập")
            || msg.Contains("chờ xử lý")
            || msg.Contains("chờ phê duyệt")
            || msg.Contains("chưa được kích hoạt")
            || msg.Contains("chưa được duyệt")
            || msg.Contains("đang chờ");
    }

    private static string? TryExtractMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("message", out var m))
                return m.GetString();
        }
        catch { }
        return null;
    }

    private static string TranslateErrorMessage(string? msg)
    {
        if (string.IsNullOrWhiteSpace(msg))
            return "Đã xảy ra lỗi. Vui lòng thử lại.";

        // Return the original message if it contains Vietnamese keywords (likely already localized)
        var lowerMsg = msg.ToLowerInvariant();
        if (lowerMsg.Contains("yêu cầu") || lowerMsg.Contains("vui lòng") || lowerMsg.Contains("đã"))
            return msg;

        // Translate common backend messages
        msg = msg.ToLowerInvariant();
        if (msg.Contains("missing google token") || msg.Contains("invalid token"))
            return "Token Google không hợp lệ. Vui lòng thử lại.";
        
        if (msg.Contains("cannot reach backend api") || msg.Contains("cannot connect"))
            return "Không thể kết nối đến máy chủ. Vui lòng thử lại sau.";
        
        if (msg.Contains("timeout"))
            return "Yêu cầu hết thời gian chờ. Vui lòng thử lại.";
        
        if (msg.Contains("invalid response"))
            return "Phản hồi từ máy chủ không hợp lệ. Vui lòng thử lại.";
            
        if (msg.Contains("reject") || msg.Contains("decline") || msg.Contains("deny") || msg.Contains("denied"))
            return "Yêu cầu của bạn đã bị từ chối. Vui lòng liên hệ trực tiếp với quản trị viên để được giải quyết.";

        // Return generic Vietnamese message if no translation found
        return msg.Contains("yêu cầu truy cập") || msg.Contains("chờ") 
            ? msg 
            : "Đã xảy ra lỗi trong quá trình đăng nhập. Vui lòng thử lại.";
    }

    private static string TranslatePendingMessage(string? msg)
    {
        if (string.IsNullOrWhiteSpace(msg))
            return "Tài khoản của bạn đang chờ phê duyệt.";

        var lowerMsg = msg.ToLowerInvariant();
        if (lowerMsg.Contains("yêu cầu") || lowerMsg.Contains("chờ") || lowerMsg.Contains("đã") || lowerMsg.Contains("chưa"))
            return msg; 

        if (lowerMsg.Contains("not active"))
            return "Tài khoản của bạn chưa được kích hoạt.";

        if (lowerMsg.Contains("access request submitted"))
            return "Yêu cầu truy cập đã được gửi. Vui lòng chờ quản trị viên phê duyệt.";

        if (lowerMsg.Contains("pending") || lowerMsg.Contains("waiting") || lowerMsg.Contains("approval"))
            return "Tài khoản của bạn đang chờ quản trị viên phê duyệt.";

        return "Yêu cầu truy cập của bạn đang chờ được xử lý.";
    }

    private record LoginResponseDto(string AccessToken, DateTime ExpiresAt, string? RefreshToken, string? TimeZoneId);
}

