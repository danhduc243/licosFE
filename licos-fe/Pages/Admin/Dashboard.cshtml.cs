using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using licos_fe.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Admin;

public sealed class DashboardModel(
    IHttpClientFactory httpClientFactory,
    ILogger<DashboardModel> logger) : PageModel
{
    private const string RoleAdmin = "ADMIN";

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<DashboardModel> _logger = logger;

    public AdminDashboardStatsDto? Stats { get; private set; }

    public DateTime? LastRefreshedUtc { get; private set; }

    public string? ErrorMessage { get; private set; }

    public bool HasAnyData =>
        Stats is not null
        && (Stats.Summary.TotalUsers > 0
            || Stats.Summary.TotalCompetitions > 0
            || Stats.Summary.TotalSubmissions > 0
            || Stats.Summary.OpenAppeals > 0
            || Stats.Summary.PendingMentorReviews > 0);

    public Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        return LoadDashboardAsync(cancellationToken);
    }

    public Task<IActionResult> OnPostRefreshAsync(CancellationToken cancellationToken)
    {
        return LoadDashboardAsync(cancellationToken);
    }

    private async Task<IActionResult> LoadDashboardAsync(CancellationToken cancellationToken)
    {
        SetPageIdentity();

        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleAdmin))
        {
            return RedirectToPage("/Index");
        }

        try
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/dashboard-stats");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await client.SendAsync(request, cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToLogin();
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                return RedirectToPage("/Index");
            }

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                ErrorMessage = string.IsNullOrWhiteSpace(body)
                    ? $"Cannot load dashboard stats ({(int)response.StatusCode})."
                    : $"Cannot load dashboard stats ({(int)response.StatusCode}). {body}";
                return Page();
            }

            Stats = await response.Content.ReadFromJsonAsync<AdminDashboardStatsDto>(cancellationToken: cancellationToken);
            if (Stats is null)
            {
                ErrorMessage = "Dashboard API returned an empty payload.";
                return Page();
            }

            LastRefreshedUtc = Stats.GeneratedAtUtc;
        }
        catch (Exception ex)
        {
            ErrorMessage = "Unexpected error while loading admin dashboard.";
            _logger.LogError(ex, "Admin dashboard load failed.");
        }

        return Page();
    }

    private void SetPageIdentity()
    {
        ViewData["Title"] = "Admin Dashboard";
        ViewData["RoleBadge"] = "Super Admin";
        ViewData["RoleBadgeColor"] = "danger";
        ViewData["RoleBadgeIcon"] = "bi-globe";
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }
}
