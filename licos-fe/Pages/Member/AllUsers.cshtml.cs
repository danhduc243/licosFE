using System.Net.Http.Headers;
using System.Text.Json;
using licos_fe.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Member;

public class AllUsersModel : PageModel
{
    private readonly IHttpClientFactory _http;

    public AllUsersModel(IHttpClientFactory http)
    {
        _http = http;
    }

    // ── Bind from query string ──
    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? FromDate { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ToDate { get; set; }

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    // ── Data ──
    public List<MemberVm> Users { get; set; } = new();
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public int PageSize { get; set; } = 18;

    public async Task OnGetAsync()
    {
        if (CurrentPage < 1) CurrentPage = 1;
        await LoadUsersAsync();
    }

    private async Task LoadUsersAsync()
    {
        try
        {
            var client = _http.CreateClient("BackendAPI");
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
            if (!string.IsNullOrWhiteSpace(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Build query string
            var qs = $"/api/user/all-members?page={CurrentPage}&pageSize={PageSize}";
            if (!string.IsNullOrWhiteSpace(Search))
                qs += $"&search={Uri.EscapeDataString(Search)}";
            if (!string.IsNullOrWhiteSpace(FromDate))
                qs += $"&fromDate={Uri.EscapeDataString(FromDate)}";
            if (!string.IsNullOrWhiteSpace(ToDate))
                qs += $"&toDate={Uri.EscapeDataString(ToDate)}";

            var json = await client.GetStringAsync(qs);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = JsonSerializer.Deserialize<AllMembersPagedResponse>(json, options);

            if (result != null)
            {
                Users = result.Items;
                TotalPages = result.TotalPages;
                TotalCount = result.TotalCount;
                CurrentPage = result.CurrentPage;
            }
        }
        catch
        {
            Users = new List<MemberVm>();
        }
    }

    // ── View Models ──
    public class MemberVm
    {
        public string UserId { get; set; } = "";
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? AvatarUrl { get; set; }
        public DateTime? CreatedAt { get; set; }
        public bool IsOnline { get; set; }
    }

    private class AllMembersPagedResponse
    {
        public List<MemberVm> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
    }
}
