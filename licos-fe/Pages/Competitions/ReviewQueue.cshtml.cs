using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Competitions;

public sealed class ReviewQueueModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<ReviewQueueModel> logger) : PageModel
{
    private const string RoleMentor = "MENTOR";
    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<ReviewQueueModel> _logger = logger;

    public IReadOnlyCollection<CompetitionResponseDto> Competitions { get; private set; } = [];

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleMentor))
        {
            FlashError = "Chỉ mentor mới có quyền duyệt cuộc thi.";
            return RedirectToPage("/Competitions/Browse");
        }

        try
        {
            Competitions = await _competitionApiClient.GetMentorReviewQueueAsync(accessToken, cancellationToken);
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = $"Không thể tải hàng chờ duyệt của mentor ({(int)ex.StatusCode}). {ex.Message}";
            _logger.LogWarning(ex, "Mentor review queue API failed.");
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi không mong muốn khi tải hàng chờ duyệt của mentor.";
            _logger.LogError(ex, "Mentor review queue page failed.");
        }

        return Page();
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }
}
