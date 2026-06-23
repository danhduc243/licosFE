using System.Net;
using System.Text.Json;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Mentor;

public sealed class MonitorModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<MonitorModel> logger) : PageModel
{
    private const string RoleMentor = "MENTOR";
    private const string StatusPaused = "PAUSED";
    private const string StatusRegistrationOpen = "REGISTRATION_OPEN";
    private const string StatusSubmissionOpen = "SUBMISSION_OPEN";
    private const string StatusJudging = "JUDGING";
    private const string StatusResultsPublished = "RESULTS_PUBLISHED";
    private const string StatusAppealOpen = "APPEAL_OPEN";
    private const string StatusAwarding = "AWARDING";

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<MonitorModel> _logger = logger;

    [BindProperty]
    public string? ActionNote { get; set; }

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public MentorMonitorDetailDto? MonitorDetail { get; private set; }

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public string? WarningMessage { get; private set; }

    public bool IsPaused =>
        string.Equals(MonitorDetail?.Competition.StatusCode, StatusPaused, StringComparison.OrdinalIgnoreCase);

    public bool CanToggle =>
        MonitorDetail is not null && (IsPaused ? MonitorDetail.Controls.CanContinue : MonitorDetail.Controls.CanSuspend);

    public string EffectiveStatusCode
    {
        get
        {
            if (MonitorDetail is null)
            {
                return "UNKNOWN";
            }

            if (IsPaused && !string.IsNullOrWhiteSpace(MonitorDetail.Competition.PreviousStatusCode))
            {
                return MonitorDetail.Competition.PreviousStatusCode.Trim().ToUpperInvariant();
            }

            return string.IsNullOrWhiteSpace(MonitorDetail.Competition.StatusCode)
                ? "UNKNOWN"
                : MonitorDetail.Competition.StatusCode.Trim().ToUpperInvariant();
        }
    }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        var loadGuard = await EnsureMonitorLoadedAsync(accessToken ?? string.Empty, id, cancellationToken);
        return loadGuard ?? Page();
    }

    public async Task<IActionResult> OnPostToggleAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        var token = accessToken ?? string.Empty;
        var loadGuard = await EnsureMonitorLoadedAsync(token, id, cancellationToken);
        if (loadGuard is not null)
        {
            return loadGuard;
        }

        if (!CanToggle)
        {
            WarningMessage = "Không thể thực hiện thao tác ở trạng thái hiện tại. Vui lòng tải lại dữ liệu giám sát.";
            return Page();
        }

        var isContinueAction = IsPaused;
        try
        {
            var request = new CompetitionWorkflowActionRequestDto
            {
                Note = TrimToNull(ActionNote)
            };

            if (isContinueAction)
            {
                await _competitionApiClient.MentorContinueAsync(token, id, request, cancellationToken);
                FlashSuccess = "Đã tiếp tục cuộc thi thành công. Các mốc thời gian chưa diễn ra sẽ được dời theo thời gian tạm dừng (nếu có dữ liệu thời điểm tạm dừng hợp lệ).";
            }
            else
            {
                await _competitionApiClient.MentorSuspendAsync(token, id, request, cancellationToken);
                FlashSuccess = "Đã tạm dừng cuộc thi thành công.";
            }

            return RedirectToPage(new { id });
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildActionErrorMessage(
                ex,
                isContinueAction ? "tiếp tục cuộc thi" : "tạm dừng cuộc thi");
            if (ex.StatusCode == HttpStatusCode.Conflict)
            {
                WarningMessage = "Trạng thái cuộc thi đã thay đổi (xung đột trạng thái). Vui lòng tải lại trang giám sát trước khi thao tác.";
            }

            _logger.LogWarning(
                ex,
                "Mentor monitor toggle failed. CompetitionId={CompetitionId}, Action={Action}",
                id,
                isContinueAction ? "CONTINUE" : "SUSPEND");

            await LoadMonitorSafelyAsync(token, id, cancellationToken);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi cập nhật trạng thái monitor.";
            _logger.LogError(ex, "Mentor monitor toggle failed unexpectedly. CompetitionId={CompetitionId}", id);

            await LoadMonitorSafelyAsync(token, id, cancellationToken);
            return Page();
        }
    }

    public string ResolveActiveStageLabel()
    {
        var stageCode = MonitorDetail?.Metrics.ActiveStageCode;
        return stageCode switch
        {
            StatusRegistrationOpen => "Đăng ký",
            StatusSubmissionOpen => "Nộp bài",
            StatusJudging => "Chấm điểm",
            StatusResultsPublished => "Đã công bố kết quả",
            StatusAppealOpen => "Mở khiếu nại",
            StatusAwarding => "Trao giải",
            _ => stageCode ?? "Không xác định"
        };
    }

    public DateTime? ResolveActiveStageDeadlineUtc()
    {
        if (MonitorDetail is null)
        {
            return null;
        }

        return MonitorDetail.Metrics.ActiveStageCode switch
        {
            StatusRegistrationOpen => MonitorDetail.Competition.RegistrationCloseAt,
            StatusSubmissionOpen => MonitorDetail.Competition.SubmissionCloseAt,
            StatusJudging => MonitorDetail.Competition.ResultsPublishedAt,
            StatusResultsPublished => MonitorDetail.Competition.AppealCloseAt,
            StatusAppealOpen => MonitorDetail.Competition.AppealCloseAt,
            _ => null
        };
    }

    public string ResolveLogActor(MentorMonitorActivityLogDto log)
    {
        if (!string.IsNullOrWhiteSpace(log.ActorDisplayName))
        {
            return log.ActorDisplayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(log.ActorEmail))
        {
            return log.ActorEmail.Trim();
        }

        return "Hệ thống";
    }

    public string? ResolveLogDetailSummary(MentorMonitorActivityLogDto log)
    {
        if (string.IsNullOrWhiteSpace(log.DetailsJson))
        {
            return null;
        }

        var normalized = log.DetailsJson.Trim();
        try
        {
            using var doc = JsonDocument.Parse(normalized);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return TrimForDisplay(normalized);
            }

            var preferredKeys = new[] { "PreviousStatus", "NewStatus", "Reason", "Note", "MentorReviewStatus", "FundingSourceCode" };
            var snippets = new List<string>();
            foreach (var key in preferredKeys)
            {
                if (!doc.RootElement.TryGetProperty(key, out var valueElement))
                {
                    continue;
                }

                var value = valueElement.ValueKind switch
                {
                    JsonValueKind.String => valueElement.GetString(),
                    JsonValueKind.Number => valueElement.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => null
                };

                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                snippets.Add($"{key}: {value}");
            }

            if (snippets.Count > 0)
            {
                return TrimForDisplay(string.Join(" | ", snippets));
            }
        }
        catch (JsonException)
        {
            // Fall back to raw details text below.
        }

        return TrimForDisplay(normalized);
    }

    private IActionResult? EnsureMentorAccess(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleMentor))
        {
            FlashError = "Chỉ mentor mới có quyền theo dõi cuộc thi vận hành.";
            return RedirectToPage("/V2/Competitions/List");
        }

        return null;
    }

    private async Task<bool> LoadMonitorDetailAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        MonitorDetail = await _competitionApiClient.GetMentorMonitorDetailAsync(
            accessToken,
            competitionId,
            cancellationToken);
        return MonitorDetail.Competition.CompetitionId != Guid.Empty;
    }

    private async Task LoadMonitorSafelyAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            await LoadMonitorDetailAsync(accessToken, competitionId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh mentor monitor detail. CompetitionId={CompetitionId}", competitionId);
        }
    }

    private async Task<IActionResult?> EnsureMonitorLoadedAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var loaded = await LoadMonitorDetailAsync(accessToken, competitionId, cancellationToken);
            return loaded ? null : NotFound();
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildActionErrorMessage(ex, "tải dữ liệu giám sát");
            if (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            if (ex.StatusCode == HttpStatusCode.Conflict)
            {
                WarningMessage = "Cuộc thi không còn trong nhóm trạng thái vận hành để giám sát (409).";
            }

            _logger.LogWarning(ex, "Failed to load mentor monitor detail. CompetitionId={CompetitionId}", competitionId);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi tải dữ liệu giám sát.";
            _logger.LogError(ex, "Unexpected mentor monitor load error. CompetitionId={CompetitionId}", competitionId);
            return Page();
        }
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static string BuildActionErrorMessage(BackendApiException ex, string actionLabel)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => $"Không thể {actionLabel}: dữ liệu không hợp lệ (400).",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => $"Không thể {actionLabel}: bạn không có quyền mentor (403).",
            HttpStatusCode.NotFound => $"Không tìm thấy cuộc thi cần {actionLabel} (404).",
            HttpStatusCode.Conflict => $"Không thể {actionLabel}: trạng thái đã thay đổi hoặc chuyển trạng thái không hợp lệ (409).",
            HttpStatusCode.InternalServerError => $"Không thể {actionLabel}: lỗi hệ thống (500).",
            _ => $"Không thể {actionLabel} ({(int)ex.StatusCode})."
        };
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string TrimForDisplay(string value)
    {
        return value.Length <= 240 ? value : $"{value[..237]}...";
    }
}
