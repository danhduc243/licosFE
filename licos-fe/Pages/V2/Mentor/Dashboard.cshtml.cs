using System.Net;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Mentor;

public sealed class DashboardModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<DashboardModel> logger) : PageModel
{
    private const string RoleMentor = "MENTOR";
    private const string StatusPaused = "PAUSED";
    private const string StatusClosed = "CLOSED";
    private const string StatusCancelled = "CANCELLED";

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<DashboardModel> _logger = logger;

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public IReadOnlyCollection<CompetitionResponseDto> PendingCompetitions { get; private set; } = [];

    public IReadOnlyCollection<CompetitionResponseDto> OngoingCompetitions { get; private set; } = [];

    public IReadOnlyCollection<CompetitionResponseDto> ClosedCompetitions { get; private set; } = [];

    public int PendingVerificationCount { get; private set; }

    public int OngoingActiveCount { get; private set; }

    public int CompletedEventsCount { get; private set; }

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        var token = accessToken ?? string.Empty;

        try
        {
            var pendingTask = _competitionApiClient.GetMentorReviewQueueAsync(token, cancellationToken);
            var monitorTask = _competitionApiClient.GetMentorMonitorQueueAsync(token, cancellationToken);
            var closedTask = _competitionApiClient.ListAsync(token, StatusClosed, false, cancellationToken);
            var cancelledTask = _competitionApiClient.ListAsync(token, StatusCancelled, false, cancellationToken);

            await Task.WhenAll(pendingTask, monitorTask, closedTask, cancelledTask);

            PendingCompetitions = pendingTask.Result
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.CompetitionCode, StringComparer.OrdinalIgnoreCase)
                .ToList();

            OngoingCompetitions = monitorTask.Result
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.CompetitionCode, StringComparer.OrdinalIgnoreCase)
                .ToList();

            ClosedCompetitions = closedTask.Result
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.CompetitionCode, StringComparer.OrdinalIgnoreCase)
                .ToList();

            PendingVerificationCount = PendingCompetitions.Count;
            OngoingActiveCount = OngoingCompetitions.Count(x => !string.Equals(x.StatusCode, StatusPaused, StringComparison.OrdinalIgnoreCase));
            CompletedEventsCount = closedTask.Result.Count + cancelledTask.Result.Count;
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildBackendErrorMessage(ex, "Không thể tải bảng điều khiển mentor");
            _logger.LogWarning(ex, "Mentor dashboard API call failed.");
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi tải bảng điều khiển mentor.";
            _logger.LogError(ex, "Mentor dashboard page failed unexpectedly.");
        }

        return Page();
    }

    public string ResolveOrganizerDisplayName(CompetitionResponseDto competition)
    {
        if (!string.IsNullOrWhiteSpace(competition.CreatedByDisplayName))
        {
            return competition.CreatedByDisplayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(competition.CreatedByEmail))
        {
            return competition.CreatedByEmail.Trim();
        }

        return "Ban tổ chức";
    }

    public string? ResolveOrganizerEmail(CompetitionResponseDto competition)
    {
        return string.IsNullOrWhiteSpace(competition.CreatedByEmail)
            ? null
            : competition.CreatedByEmail.Trim();
    }

    public string ResolveOrganizerAvatarUrl(CompetitionResponseDto competition)
    {
        if (!string.IsNullOrWhiteSpace(competition.CreatedByAvatarUrl))
        {
            return competition.CreatedByAvatarUrl.Trim();
        }

        var seed = ResolveOrganizerDisplayName(competition);
        return $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(seed)}&background=0d6efd&color=fff";
    }

    private IActionResult? EnsureMentorAccess(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleMentor))
        {
            FlashError = "Chỉ mentor mới có quyền truy cập khu vực này.";
            return RedirectToPage("/V2/Competitions/List");
        }

        return null;
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static string BuildBackendErrorMessage(BackendApiException ex, string prefix)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => $"{prefix}: yêu cầu chưa hợp lệ (400).",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => "Bạn không có quyền truy cập bảng điều khiển mentor.",
            HttpStatusCode.NotFound => $"{prefix}: không tìm thấy dữ liệu (404).",
            HttpStatusCode.Conflict => $"{prefix}: dữ liệu đang xung đột trạng thái (409).",
            HttpStatusCode.InternalServerError => $"{prefix}: lỗi hệ thống (500).",
            _ => $"{prefix}: thất bại ({(int)ex.StatusCode})."
        };
    }
}
