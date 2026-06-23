using System.Net;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Competitions;

public sealed class ListModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<ListModel> logger,
    IConfiguration config) : PageModel
{
    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<ListModel> _logger = logger;
    private readonly IConfiguration _config = config;

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Group { get; set; }

    public AuthCompetitionGroupedListDto GroupedCompetitions { get; private set; } = new();

    public string? ErrorMessage { get; private set; }

    [TempData]
    public string? FlashError { get; set; }

    [TempData]
    public string? FlashSuccess { get; set; }

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string BackendHubUrl { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        BackendHubUrl = BuildBackendHubUrl();
        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);

        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToPage("/Auth/Login", new { returnUrl = Request.Path + Request.QueryString });
        }

        try
        {
            GroupedCompetitions = await _competitionApiClient.GetAuthCompetitionListAsync(
                accessToken,
                Status,
                cancellationToken);
        }
        catch (BackendApiException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToPage("/Auth/Login", new { returnUrl = Request.Path + Request.QueryString });
            }

            ErrorMessage = $"Không thể tải danh sách cuộc thi ({(int)ex.StatusCode}).";
            _logger.LogWarning(ex, "Failed to load v2 competition list.");
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi tải danh sách cuộc thi.";
            _logger.LogError(ex, "Unexpected error on v2 competition list page.");
        }

        return Page();
    }

    private string BuildBackendHubUrl()
    {
        var baseUrl =
            _config["Api:BaseUrl"]
            ?? _config["BackendApiUrl"]
            ?? "https://localhost:7097";

        return $"{baseUrl.TrimEnd('/')}/notificationHub";
    }
}
