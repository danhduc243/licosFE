using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Auth;

public class LogoutModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;

    public LogoutModel(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var accessToken = Request.Cookies["access_token"];
        var refreshToken = Request.Cookies["refresh_token"];

        if (!string.IsNullOrEmpty(accessToken) && !string.IsNullOrEmpty(refreshToken))
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            try
            {
                await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken });
            }
            catch
            {
                // Ignore backend errors during logout
            }
        }

        Response.Cookies.Delete("access_token");
        Response.Cookies.Delete("refresh_token");
        TempData.Clear();
        return RedirectToPage("/Auth/Login");
    }
}