using System.Net;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Competitions;

public sealed class ManageModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<ManageModel> logger) : PageModel
{
    private const string RoleOrganizer = "ORGANIZER";
    private const string StatusPaused = "PAUSED";
    private const string StatusDraft = "DRAFT";
    private const string StatusAwarding = "AWARDING";
    private const string StatusAwarded = "AWARDED";
    private const string StatusClosed = "CLOSED";
    private const string StatusCancelled = "CANCELLED";
    private const string StatusAppealOpen = "APPEAL_OPEN";

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<ManageModel> _logger = logger;

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    [BindProperty]
    public string? ForceCloseAppealsReason { get; set; }

    public CompetitionResponseDto? Competition { get; private set; }

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public string EffectiveStatusCode { get; private set; } = "UNKNOWN";

    public bool IsRequestPublishEnabled { get; private set; }

    public string RequestPublishHint { get; private set; } = "";

    public bool IsFinalizationEnabled { get; private set; }

    public string FinalizationHint { get; private set; } =
        "Chỉ khả dụng khi trạng thái hiện tại là Đã trao giải.";

    public bool IsSubmissionScoringEnabled { get; private set; }

    public string SubmissionScoringHint { get; private set; } =
        "Chỉ khả dụng cho organizer được gán chấm điểm khi cuộc thi ở trạng thái JUDGING.";

    public bool IsParticipantsManagementEnabled { get; private set; }

    public string ParticipantsManagementHint { get; private set; } =
        "Quản lý người tham gia chỉ khả dụng trước giai đoạn chốt kết quả.";

    public bool IsForceCloseAppealsEnabled { get; private set; }

    public string ForceCloseAppealsHint { get; private set; } =
        "Chỉ khả dụng cho organizer tạo cuộc thi khi trạng thái APPEAL_OPEN đã quá hạn AppealCloseAt.";

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        var loaded = await LoadCompetitionStateAsync(accessToken!, id, cancellationToken);
        if (!loaded)
        {
            return NotFound();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSubmitReviewAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        try
        {
            var competition = await _competitionApiClient.GetByIdAsync(accessToken!, id, cancellationToken);
            if (competition is null)
            {
                FlashError = "Không tìm thấy cuộc thi để gửi yêu cầu mentor duyệt.";
                return RedirectToPage("/V2/Competitions/List");
            }

            if (!string.Equals(competition.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase))
            {
                FlashError = "Chỉ có thể gửi yêu cầu mentor duyệt khi cuộc thi đang ở trạng thái DRAFT.";
                return RedirectToPage(new { id });
            }

            if (!competition.BannerId.HasValue)
            {
                FlashError = "Thiếu BannerId nên chưa thể gửi yêu cầu mentor duyệt.";
                return RedirectToPage(new { id });
            }

            await _competitionApiClient.SubmitMentorReviewAsync(
                accessToken!,
                id,
                new CompetitionWorkflowActionRequestDto { Note = "Gửi từ trang quản lý V2." },
                cancellationToken);

            FlashSuccess = "Đã gửi yêu cầu mentor duyệt thành công.";
            return RedirectToPage(new { id });
        }
        catch (BackendApiException ex)
        {
            _logger.LogWarning(
                ex,
                "Submit mentor review failed on manage hub. CompetitionId={CompetitionId}",
                id);
            FlashError = BuildBackendErrorMessage(ex);
            return RedirectToPage(new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error while submitting mentor review on manage hub. CompetitionId={CompetitionId}",
                id);
            FlashError = "Phát sinh lỗi ngoài dự kiến khi gửi yêu cầu mentor duyệt.";
            return RedirectToPage(new { id });
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        try
        {
            await _competitionApiClient.DeleteOrCancelAsync(accessToken!, id, cancellationToken);
            FlashSuccess = "Đã xử lý thành công thao tác xóa/hủy cuộc thi.";
            return RedirectToPage("/V2/Competitions/List");
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildBackendErrorMessage(ex);
            UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
            var loaded = await LoadCompetitionStateAsync(accessToken!, id, cancellationToken);
            if (!loaded)
            {
                return RedirectToPage("/V2/Competitions/List");
            }

            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Phát sinh lỗi ngoài dự kiến khi xóa/hủy cuộc thi.";
            _logger.LogError(ex, "Unexpected delete/cancel error on manage hub. CompetitionId={CompetitionId}", id);
            UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
            var loaded = await LoadCompetitionStateAsync(accessToken!, id, cancellationToken);
            if (!loaded)
            {
                return RedirectToPage("/V2/Competitions/List");
            }

            return Page();
        }
    }

    public async Task<IActionResult> OnPostForceCloseAppealsProceedAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        var reason = string.IsNullOrWhiteSpace(ForceCloseAppealsReason)
            ? null
            : ForceCloseAppealsReason.Trim();
        if (reason is null)
        {
            FlashError = "Vui lòng nhập lý do trước khi force close appeals.";
            return RedirectToPage(new { id });
        }

        try
        {
            var result = await _competitionApiClient.ForceCloseAppealsAndProceedAsync(
                accessToken!,
                id,
                new CompetitionForceCloseAppealsProceedRequestDto
                {
                    Reason = reason
                },
                cancellationToken);

            var successMessage = $"Đã force close {result.ForceClosedAppealCount} appeal và cập nhật trạng thái cuộc thi từ {result.PreviousStatus} sang {result.CurrentStatus}.";
            if (!result.TransitionApplied)
            {
                var warning = string.IsNullOrWhiteSpace(result.WarningMessage)
                    ? "Scheduler chưa áp dụng transition trong chu kỳ vừa chạy."
                    : result.WarningMessage;
                successMessage = $"{successMessage} Lưu ý: {warning}";
            }

            FlashSuccess = successMessage;
            return RedirectToPage(new { id });
        }
        catch (BackendApiException ex)
        {
            FlashError = BuildForceCloseErrorMessage(ex);
            return RedirectToPage(new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error while forcing close appeals and proceeding. CompetitionId={CompetitionId}",
                id);
            FlashError = "Phát sinh lỗi ngoài dự kiến khi force close appeals và chuyển tiếp trạng thái.";
            return RedirectToPage(new { id });
        }
    }

    private async Task<bool> LoadCompetitionStateAsync(string accessToken, Guid competitionId, CancellationToken cancellationToken)
    {
        Competition = await _competitionApiClient.GetByIdAsync(accessToken, competitionId, cancellationToken);
        if (Competition is null)
        {
            return false;
        }

        ApplyDerivedHubState(Competition);
        return true;
    }

    private void ApplyDerivedHubState(CompetitionResponseDto competition)
    {
        EffectiveStatusCode = GetEffectiveStatusCode(competition.StatusCode, competition.PreviousStatusCode);

        IsRequestPublishEnabled = string.Equals(competition.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase);
        RequestPublishHint = IsRequestPublishEnabled
            ? ""
            : "Chỉ có thể gửi yêu cầu mentor duyệt khi trạng thái hiện tại là DRAFT.";

        IsFinalizationEnabled = string.Equals(
            competition.StatusCode,
            StatusAwarded,
            StringComparison.OrdinalIgnoreCase);
        FinalizationHint = IsFinalizationEnabled
            ? "Đủ điều kiện bắt đầu giai đoạn chốt kết quả khi cuộc thi đã ở trạng thái Đã trao giải."
            : "Giai đoạn chốt kết quả chỉ khả dụng khi trạng thái hiện tại là Đã trao giải.";

        IsParticipantsManagementEnabled = !IsParticipantsManagementLockedStatus(EffectiveStatusCode);
        ParticipantsManagementHint = IsParticipantsManagementEnabled
            ? string.Empty
            : "Quản lý người tham gia chỉ khả dụng trước giai đoạn chốt kết quả (trước AWARDING).";

        ApplyForceCloseAppealsState(competition);

        var isJudgingNow = string.Equals(competition.StatusCode, "JUDGING", StringComparison.OrdinalIgnoreCase);
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            IsSubmissionScoringEnabled = false;
            SubmissionScoringHint = "Không xác định được người dùng hiện tại để kiểm tra phân công chấm điểm.";
            return;
        }

        var isAssignedOrganizerJudge = competition.OrganizerJudgeUserIds.Contains(currentUserId);
        IsSubmissionScoringEnabled = isAssignedOrganizerJudge && isJudgingNow;
        SubmissionScoringHint = IsSubmissionScoringEnabled
            ? "Bạn được phân công chấm điểm và có thể mở trang chấm điểm bài nộp."
            : isAssignedOrganizerJudge
                ? "Cuộc thi chưa ở trạng thái JUDGING nên chưa thể chấm điểm bài nộp."
                : "Bạn không được gán nhiệm vụ chấm điểm cho cuộc thi này.";
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        // Prefer HttpContext.User claims when available.
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue("nameid")
            ?? User.FindFirstValue("id");
        if (Guid.TryParse(userIdClaim, out userId))
        {
            return true;
        }

        // Fallback: parse user id directly from access token cookie.
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            userId = Guid.Empty;
            return false;
        }

        try
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
            var tokenUserIdClaim = jwt.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)
                ?? jwt.Claims.FirstOrDefault(c => c.Type == "sub")
                ?? jwt.Claims.FirstOrDefault(c => c.Type == "nameid")
                ?? jwt.Claims.FirstOrDefault(c => c.Type == "id");

            return Guid.TryParse(tokenUserIdClaim?.Value, out userId);
        }
        catch
        {
            userId = Guid.Empty;
            return false;
        }
    }

    private IActionResult? EnsureOrganizerAccess(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
        {
            FlashError = "Chỉ ORGANIZER mới có quyền quản lý cuộc thi.";
            return RedirectToPage("/V2/Competitions/List");
        }

        return null;
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static string GetEffectiveStatusCode(string? statusCode, string? previousStatusCode)
    {
        if (string.Equals(statusCode, StatusPaused, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(previousStatusCode))
        {
            return previousStatusCode.Trim().ToUpperInvariant();
        }

        return string.IsNullOrWhiteSpace(statusCode)
            ? "UNKNOWN"
            : statusCode.Trim().ToUpperInvariant();
    }

    private static bool IsParticipantsManagementLockedStatus(string effectiveStatusCode)
    {
        return string.Equals(effectiveStatusCode, StatusAwarding, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatusCode, StatusAwarded, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    private void ApplyForceCloseAppealsState(CompetitionResponseDto competition)
    {
        if (!TryGetCurrentUserId(out var currentUserId))
        {
            IsForceCloseAppealsEnabled = false;
            ForceCloseAppealsHint = "Không xác định được người dùng hiện tại để kiểm tra quyền force close appeals.";
            return;
        }

        if (competition.CreatedByUserId != currentUserId)
        {
            IsForceCloseAppealsEnabled = false;
            ForceCloseAppealsHint = "Chỉ organizer tạo cuộc thi mới được force close appeals.";
            return;
        }

        if (!string.Equals(competition.StatusCode, StatusAppealOpen, StringComparison.OrdinalIgnoreCase))
        {
            IsForceCloseAppealsEnabled = false;
            ForceCloseAppealsHint = "Chỉ khả dụng khi cuộc thi đang ở trạng thái APPEAL_OPEN.";
            return;
        }

        if (!competition.AppealCloseAt.HasValue)
        {
            IsForceCloseAppealsEnabled = false;
            ForceCloseAppealsHint = "Không thể force close appeals vì cuộc thi chưa có mốc AppealCloseAt.";
            return;
        }

        if (DateTime.UtcNow < competition.AppealCloseAt.Value)
        {
            IsForceCloseAppealsEnabled = false;
            ForceCloseAppealsHint = "Chỉ khả dụng khi đã qua mốc AppealCloseAt.";
            return;
        }

        IsForceCloseAppealsEnabled = true;
        ForceCloseAppealsHint = "Thao tác này sẽ đóng cưỡng bức các appeal chưa xử lý và chạy chuyển tiếp trạng thái.";
    }

    private static string BuildForceCloseErrorMessage(BackendApiException ex)
    {
        var cleanedMessage = CleanBackendMessage(ex.Message);
        if (string.IsNullOrWhiteSpace(cleanedMessage))
        {
            return BuildBackendErrorMessage(ex);
        }

        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => $"Force close appeals thất bại (400): {cleanedMessage}",
            HttpStatusCode.Forbidden => $"Bạn không có quyền force close appeals (403): {cleanedMessage}",
            HttpStatusCode.Conflict => $"Không thể force close appeals do xung đột trạng thái/chính sách (409): {cleanedMessage}",
            HttpStatusCode.NotFound => "Không tìm thấy cuộc thi cần force close appeals (404).",
            HttpStatusCode.InternalServerError => "Force close appeals thất bại do lỗi hệ thống (500).",
            _ => $"Force close appeals thất bại ({(int)ex.StatusCode}): {cleanedMessage}"
        };
    }

    private static string? CleanBackendMessage(string? rawMessage)
    {
        if (string.IsNullOrWhiteSpace(rawMessage))
        {
            return null;
        }

        var trimmed = rawMessage.Trim();

        if (trimmed.StartsWith("{", StringComparison.Ordinal) && trimmed.EndsWith("}", StringComparison.Ordinal))
        {
            try
            {
                using var json = JsonDocument.Parse(trimmed);
                if (json.RootElement.TryGetProperty("message", out var messageElement))
                {
                    return messageElement.GetString();
                }
            }
            catch (JsonException)
            {
                // Fallback to raw text.
            }
        }

        if ((trimmed.StartsWith("\"", StringComparison.Ordinal) && trimmed.EndsWith("\"", StringComparison.Ordinal))
            || (trimmed.StartsWith("'", StringComparison.Ordinal) && trimmed.EndsWith("'", StringComparison.Ordinal)))
        {
            return trimmed[1..^1];
        }

        return trimmed;
    }

    private static string BuildBackendErrorMessage(BackendApiException ex)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Yêu cầu chưa hợp lệ (400). Vui lòng kiểm tra lại dữ liệu.",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác này.",
            HttpStatusCode.NotFound => "Không tìm thấy dữ liệu (404).",
            HttpStatusCode.Conflict => "Xung đột trạng thái/chính sách (409). Vui lòng tải lại và thử lại.",
            HttpStatusCode.InternalServerError => "Thao tác thất bại do lỗi hệ thống (500).",
            _ => $"Thao tác thất bại ({(int)ex.StatusCode})."
        };
    }

}
