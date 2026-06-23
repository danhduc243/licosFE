using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using licos_fe.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Admin
{
    public class UserManagementModel : PageModel
    {
        private readonly IHttpClientFactory _http;

        public UserManagementModel(IHttpClientFactory http)
        {
            _http = http;
        }

        // --- Filter properties (bound from query string) ---
        [BindProperty(SupportsGet = true)]
        public string? Search { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? DateFrom { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? DateTo { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Role { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public int CurrentPage { get; set; } = 1;

        // --- Data properties ---
        public List<AllUserVm> AllUsers { get; set; } = new();
        public int TotalPages { get; set; } = 1;
        public int TotalCount { get; set; } = 0;
        public int PageSize { get; set; } = 10;

        public string? Message { get; set; }
        public string? Error { get; set; }

        // Current logged-in admin ID
        public string CurrentUserId { get; set; } = "";

        public async Task OnGetAsync()
        {
            if (CurrentPage < 1) CurrentPage = 1;
            ExtractCurrentUserId();
            await LoadAllUsersAsync();
        }

        // POST handler: update roles for a user
        public async Task<IActionResult> OnPostSetRolesAsync(string userId, string roles)
        {
            try
            {
                var client = CreateAuthedBeClient();
                var roleList = roles.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(r => r.Trim()).ToList();
                var res = await client.PostAsJsonAsync($"/api/admin/users/{userId}/set-roles", new { roles = roleList });

                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync();
                    return new JsonResult(new { success = false, message = TryExtractMessage(body) ?? $"Error {(int)res.StatusCode}" });
                }

                return new JsonResult(new { success = true, message = "Roles updated." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = ex.Message });
            }
        }

        // POST handler: update status for a user
        public async Task<IActionResult> OnPostSetStatusAsync(string userId, string newStatus)
        {
            try
            {
                var client = CreateAuthedBeClient();
                var res = await client.PostAsJsonAsync($"/api/admin/users/{userId}/set-status", new { status = newStatus });

                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync();
                    return new JsonResult(new { success = false, message = TryExtractMessage(body) ?? $"Error {(int)res.StatusCode}" });
                }

                return new JsonResult(new { success = true, message = $"Status changed to {newStatus}." });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = ex.Message });
            }
        }

        private async Task LoadAllUsersAsync()
        {
            try
            {
                var client = CreateAuthedBeClient();

                var queryParams = new List<string>
                {
                    $"page={CurrentPage}",
                    $"pageSize={PageSize}"
                };

                if (!string.IsNullOrWhiteSpace(Search))
                    queryParams.Add($"search={Uri.EscapeDataString(Search)}");
                if (!string.IsNullOrWhiteSpace(DateFrom))
                    queryParams.Add($"dateFrom={Uri.EscapeDataString(DateFrom)}");
                if (!string.IsNullOrWhiteSpace(DateTo))
                    queryParams.Add($"dateTo={Uri.EscapeDataString(DateTo)}");
                if (!string.IsNullOrWhiteSpace(Role))
                    queryParams.Add($"role={Uri.EscapeDataString(Role)}");
                if (!string.IsNullOrWhiteSpace(Status))
                    queryParams.Add($"status={Uri.EscapeDataString(Status)}");

                var url = $"/api/admin/all-users?{string.Join("&", queryParams)}";
                var json = await client.GetStringAsync(url);
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var result = JsonSerializer.Deserialize<AllUsersPagedResponse>(json, options);

                if (result != null)
                {
                    AllUsers = result.Items;
                    TotalPages = result.TotalPages;
                    TotalCount = result.TotalCount;
                    CurrentPage = result.CurrentPage;
                }
            }
            catch
            {
                AllUsers = new List<AllUserVm>();
            }
        }

        private void ExtractCurrentUserId()
        {
            try
            {
                var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
                if (!string.IsNullOrEmpty(token))
                {
                    var handler = new JwtSecurityTokenHandler();
                    var jwt = handler.ReadJwtToken(token);
                    CurrentUserId = jwt.Claims
                        .FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)
                        ?.Value ?? "";
                }
            }
            catch
            {
                CurrentUserId = "";
            }
        }

        private HttpClient CreateAuthedBeClient()
        {
            var client = _http.CreateClient("BackendAPI");
            var token = Request.Cookies["access_token"];
            if (!string.IsNullOrWhiteSpace(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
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

        // Build query string preserving current filters for pagination links
        public string BuildQueryString(int page)
        {
            var qs = new List<string> { $"currentPage={page}" };
            if (!string.IsNullOrWhiteSpace(Search)) qs.Add($"search={Uri.EscapeDataString(Search)}");
            if (!string.IsNullOrWhiteSpace(DateFrom)) qs.Add($"dateFrom={Uri.EscapeDataString(DateFrom)}");
            if (!string.IsNullOrWhiteSpace(DateTo)) qs.Add($"dateTo={Uri.EscapeDataString(DateTo)}");
            if (!string.IsNullOrWhiteSpace(Role)) qs.Add($"role={Uri.EscapeDataString(Role)}");
            if (!string.IsNullOrWhiteSpace(Status)) qs.Add($"status={Uri.EscapeDataString(Status)}");
            return string.Join("&", qs);
        }

        public class AllUserVm
        {
            public string UserId { get; set; } = "";
            public string Email { get; set; } = "";
            public string? FullName { get; set; }
            public string Status { get; set; } = "";
            public DateTime? CreatedAt { get; set; }
            public List<string> Roles { get; set; } = new();
        }

        private class AllUsersPagedResponse
        {
            public List<AllUserVm> Items { get; set; } = new();
            public int TotalCount { get; set; }
            public int TotalPages { get; set; }
            public int CurrentPage { get; set; }
            public int PageSize { get; set; }
        }
    }
}
