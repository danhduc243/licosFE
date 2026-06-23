using System.Net;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Mentor;

public sealed class ClosedModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<ClosedModel> logger) : PageModel
{
    private const string RoleMentor = "MENTOR";

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<ClosedModel> _logger = logger;

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public MentorClosedCompetitionReportDto? Report { get; private set; }

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);

        try
        {
            Report = await _competitionApiClient.GetMentorClosedReportAsync(
                accessToken ?? string.Empty,
                id,
                cancellationToken);
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildBackendErrorMessage(ex, "Không thể tải báo cáo cuộc thi đã đóng");
            _logger.LogWarning(ex, "Mentor closed report API call failed. CompetitionId={CompetitionId}", id);
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi tải báo cáo cuộc thi đã đóng.";
            _logger.LogError(ex, "Mentor closed report failed unexpectedly. CompetitionId={CompetitionId}", id);
        }

        return Page();
    }

    public string ResolveAwardRecipientLabel(MentorClosedCompetitionAwardEvidenceDto award)
    {
        if (!string.IsNullOrWhiteSpace(award.TeamName))
        {
            return $"Đội: {award.TeamName.Trim()}";
        }

        if (!string.IsNullOrWhiteSpace(award.UserName))
        {
            return $"Cá nhân: {award.UserName.Trim()}";
        }

        return "Không xác định";
    }

    private IActionResult? EnsureMentorAccess(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            var returnUrl = $"{Request.Path}{Request.QueryString}";
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleMentor))
        {
            FlashError = "Chỉ mentor mới có quyền truy cập khu vực này.";
            return RedirectToPage("/V2/Competitions/List");
        }

        return null;
    }

    private static string BuildBackendErrorMessage(BackendApiException ex, string prefix)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => $"{prefix}: yêu cầu chưa hợp lệ (400).",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => $"{prefix}: bạn không có quyền mentor (403).",
            HttpStatusCode.NotFound => $"{prefix}: không tìm thấy cuộc thi (404).",
            HttpStatusCode.Conflict => $"{prefix}: chỉ hỗ trợ cho competition ở trạng thái CLOSED (409).",
            HttpStatusCode.InternalServerError => $"{prefix}: lỗi hệ thống (500).",
            _ => $"{prefix}: thất bại ({(int)ex.StatusCode})."
        };
    }
}
