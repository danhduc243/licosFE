using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using licos_fe.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Admin;

public sealed class CompetitionStatusDemoModel(
    IHttpClientFactory httpClientFactory,
    ILogger<CompetitionStatusDemoModel> logger) : PageModel
{
    private const string RoleAdmin = "ADMIN";

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<CompetitionStatusDemoModel> _logger = logger;

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    public AdminCompetitionStatusDemoListDto? Data { get; private set; }

    public AdminCompetitionStatusAdvanceResponseDto? LastAdvanceResult { get; private set; }

    public string? ErrorMessage { get; private set; }

    public string? SuccessMessage { get; private set; }

    public Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        return LoadPageAsync(cancellationToken);
    }

    public Task<IActionResult> OnPostRefreshAsync(CancellationToken cancellationToken)
    {
        return LoadPageAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAdvanceAsync(Guid competitionId, CancellationToken cancellationToken)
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

        var client = _httpClientFactory.CreateClient("BackendAPI");
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/admin/competition-status-demo/{competitionId}/advance");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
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
                ErrorMessage = response.StatusCode switch
                {
                    HttpStatusCode.BadRequest => $"Yêu cầu chưa hợp lệ (400). {TryExtractMessage(body)}",
                    HttpStatusCode.NotFound => $"Không tìm thấy cuộc thi (404). {TryExtractMessage(body)}",
                    HttpStatusCode.Conflict => $"Xung đột trạng thái/chính sách (409). {TryExtractMessage(body)}",
                    HttpStatusCode.InternalServerError => $"Lỗi hệ thống khi chuyển trạng thái (500). {TryExtractMessage(body)}",
                    _ => $"Không thể chuyển trạng thái demo ({(int)response.StatusCode}). {TryExtractMessage(body)}"
                };
            }
            else
            {
                LastAdvanceResult = await response.Content.ReadFromJsonAsync<AdminCompetitionStatusAdvanceResponseDto>(cancellationToken: cancellationToken);
                SuccessMessage = LastAdvanceResult is null
                    ? "Đã chạy chuyển trạng thái demo."
                    : $"Đã chạy demo cho cuộc thi {LastAdvanceResult.CompetitionId}. Trạng thái: {LastAdvanceResult.PreviousStatusCode} -> {LastAdvanceResult.CurrentStatusCode}.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = "Lỗi không mong đợi khi chạy chuyển trạng thái demo.";
            _logger.LogError(ex, "Failed to advance admin competition status demo for {CompetitionId}", competitionId);
        }

        await LoadCompetitionsAsync(accessToken, cancellationToken);
        return Page();
    }

    private async Task<IActionResult> LoadPageAsync(CancellationToken cancellationToken)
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

        await LoadCompetitionsAsync(accessToken, cancellationToken);
        return Page();
    }

    private async Task LoadCompetitionsAsync(string accessToken, CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var query = new Dictionary<string, string?>();
            if (!string.IsNullOrWhiteSpace(Search))
            {
                query["search"] = Search.Trim();
            }

            if (!string.IsNullOrWhiteSpace(Status))
            {
                query["status"] = Status.Trim().ToUpperInvariant();
            }

            var path = "/api/admin/competition-status-demo/competitions";
            if (query.Count > 0)
            {
                var queryString = string.Join("&",
                    query.Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value ?? string.Empty)}"));
                path = $"{path}?{queryString}";
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                ErrorMessage = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return;
            }

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                ErrorMessage = $"Không tải được danh sách cuộc thi demo ({(int)response.StatusCode}). {TryExtractMessage(body)}";
                return;
            }

            Data = await response.Content.ReadFromJsonAsync<AdminCompetitionStatusDemoListDto>(cancellationToken: cancellationToken);
            if (Data is null)
            {
                ErrorMessage = "API trả về dữ liệu rỗng cho danh sách demo chuyển trạng thái.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = "Lỗi không mong đợi khi tải dữ liệu demo chuyển trạng thái.";
            _logger.LogError(ex, "Failed to load admin competition status demo list");
        }
    }

    private void SetPageIdentity()
    {
        ViewData["Title"] = "Demo chuyển trạng thái cuộc thi";
        ViewData["ActivePage"] = "CompetitionStatusDemo";
        ViewData["RoleBadge"] = "Super Admin";
        ViewData["RoleBadgeColor"] = "danger";
        ViewData["RoleBadgeIcon"] = "bi-globe";
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static string TryExtractMessage(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return string.Empty;
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                {
                    return message.GetString() ?? string.Empty;
                }
            }
        }
        catch
        {
            // ignore parse failures and fallback to raw body
        }

        return body.Trim();
    }
}
