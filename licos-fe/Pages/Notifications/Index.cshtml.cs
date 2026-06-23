using licos_fe.DTOs.Notification;
using licos_fe.Auth;
using licos_fe.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace licos_fe.Pages.Notifications
{
    public class IndexModel(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<IndexModel> logger
    ) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<IndexModel> _logger = logger;
        public List<NotificationResponseDTO> Notifications { get; set; } = [];

        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 6;
        public int TotalPages { get; set; }
        public bool HasNextPage => PageNumber < TotalPages;

        public async Task<IActionResult> OnGetAsync(int pageNumber = 1, int pageSize = 6)
        {
            PageNumber = pageNumber;
            PageSize = pageSize;
            var client = GetAuthenticatedClient();

            var res = await client.GetAsync($"api/notification/GetMyNotifications?page={pageNumber}&pageSize={pageSize}");

            if (!res.IsSuccessStatusCode)
                return RedirectToLogin();

            var json = await res.Content.ReadAsStringAsync();

            var result = JsonSerializer.Deserialize<NotificationListResponse>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Notifications = result?.Notifications ?? [];
            var totalCount = result?.TotalCount ?? Notifications.Count;

            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            return Page();
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        private RedirectResult RedirectToLogin()
        {
            var returnUrl = $"{Request.Path}{Request.QueryString}";
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }
    }
}
