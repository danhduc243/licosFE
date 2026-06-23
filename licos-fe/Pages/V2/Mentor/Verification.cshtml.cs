using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Mentor;

public sealed class VerificationModel(
    ICompetitionApiClient competitionApiClient,
    IHttpClientFactory httpClientFactory,
    ILogger<VerificationModel> logger) : PageModel
{
    private const string RoleMentor = "MENTOR";
    private const string MentorReviewPending = "PENDING";

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<VerificationModel> _logger = logger;

    [BindProperty]
    public string? ActionNote { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Vui lòng nhập lý do từ chối.")]
    public string? RejectionReason { get; set; }

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public CompetitionResponseDto? Competition { get; private set; }

    public IReadOnlyCollection<ScoringCriterionResponseDto> ScoringCriteria { get; private set; } = [];

    public IReadOnlyCollection<PrizeDto> Prizes { get; private set; } = [];

    public string? BannerPreviewUrl { get; private set; }

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public string? WarningMessage { get; private set; }

    public bool IsPendingMentorReview =>
        string.Equals(Competition?.MentorReviewStatusCode, MentorReviewPending, StringComparison.OrdinalIgnoreCase);

    public string EffectiveStatusCode
    {
        get
        {
            if (Competition is null)
            {
                return "UNKNOWN";
            }

            if (string.Equals(Competition.StatusCode, "PAUSED", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(Competition.PreviousStatusCode))
            {
                return Competition.PreviousStatusCode.Trim().ToUpperInvariant();
            }

            return string.IsNullOrWhiteSpace(Competition.StatusCode)
                ? "UNKNOWN"
                : Competition.StatusCode.Trim().ToUpperInvariant();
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
        var loadGuard = await EnsurePageStateLoadedAsync(accessToken ?? string.Empty, id, cancellationToken);
        return loadGuard ?? Page();
    }

    public async Task<IActionResult> OnPostApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        var loadGuard = await EnsurePageStateLoadedAsync(accessToken ?? string.Empty, id, cancellationToken);
        if (loadGuard is not null)
        {
            return loadGuard;
        }

        if (!IsPendingMentorReview)
        {
            WarningMessage = "Cuộc thi không còn ở trạng thái chờ duyệt. Dữ liệu có thể đã được mentor khác xử lý.";
            return Page();
        }

        try
        {
            await _competitionApiClient.MentorApproveAsync(
                accessToken ?? string.Empty,
                id,
                new CompetitionWorkflowActionRequestDto
                {
                    Note = TrimToNull(ActionNote)
                },
                cancellationToken);

            FlashSuccess = "Đã phê duyệt cuộc thi thành công.";
            return RedirectToPage("/V2/Mentor/Dashboard");
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildActionErrorMessage(ex, "phê duyệt cuộc thi");
            if (ex.StatusCode == HttpStatusCode.Conflict)
            {
                WarningMessage = "Trạng thái cuộc thi đã thay đổi. Vui lòng tải lại trước khi thao tác tiếp.";
            }

            _logger.LogWarning(ex, "Mentor approve failed in verification page. CompetitionId={CompetitionId}", id);

            await LoadPageStateSafelyAsync(accessToken ?? string.Empty, id, cancellationToken);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi phê duyệt cuộc thi.";
            _logger.LogError(ex, "Mentor approve failed unexpectedly. CompetitionId={CompetitionId}", id);

            await LoadPageStateSafelyAsync(accessToken ?? string.Empty, id, cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostRejectAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        var loadGuard = await EnsurePageStateLoadedAsync(accessToken ?? string.Empty, id, cancellationToken);
        if (loadGuard is not null)
        {
            return loadGuard;
        }

        if (!IsPendingMentorReview)
        {
            WarningMessage = "Cuộc thi không còn ở trạng thái chờ duyệt. Dữ liệu có thể đã được mentor khác xử lý.";
            return Page();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _competitionApiClient.MentorRejectAsync(
                accessToken ?? string.Empty,
                id,
                new CompetitionMentorRejectRequestDto
                {
                    Reason = RejectionReason?.Trim() ?? string.Empty
                },
                cancellationToken);

            FlashSuccess = "Đã từ chối cuộc thi và gửi phản hồi cho organizer.";
            return RedirectToPage("/V2/Mentor/Dashboard");
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildActionErrorMessage(ex, "từ chối cuộc thi");
            if (ex.StatusCode == HttpStatusCode.Conflict)
            {
                WarningMessage = "Trạng thái cuộc thi đã thay đổi. Vui lòng tải lại trước khi thao tác tiếp.";
            }

            _logger.LogWarning(ex, "Mentor reject failed in verification page. CompetitionId={CompetitionId}", id);

            await LoadPageStateSafelyAsync(accessToken ?? string.Empty, id, cancellationToken);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi từ chối cuộc thi.";
            _logger.LogError(ex, "Mentor reject failed unexpectedly. CompetitionId={CompetitionId}", id);

            await LoadPageStateSafelyAsync(accessToken ?? string.Empty, id, cancellationToken);
            return Page();
        }
    }

    public string ResolveOrganizerDisplayName()
    {
        if (Competition is null)
        {
            return "Ban tổ chức";
        }

        if (!string.IsNullOrWhiteSpace(Competition.CreatedByDisplayName))
        {
            return Competition.CreatedByDisplayName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(Competition.CreatedByEmail))
        {
            return Competition.CreatedByEmail.Trim();
        }

        return "Ban tổ chức";
    }

    public string? ResolveOrganizerEmail()
    {
        if (Competition is null || string.IsNullOrWhiteSpace(Competition.CreatedByEmail))
        {
            return null;
        }

        return Competition.CreatedByEmail.Trim();
    }

    public string ResolveOrganizerAvatarUrl()
    {
        if (!string.IsNullOrWhiteSpace(Competition?.CreatedByAvatarUrl))
        {
            return Competition.CreatedByAvatarUrl.Trim();
        }

        var seed = ResolveOrganizerDisplayName();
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
            FlashError = "Chỉ mentor mới có quyền xác thực cuộc thi.";
            return RedirectToPage("/V2/Competitions/List");
        }

        return null;
    }

    private async Task<bool> LoadPageStateAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionApiClient.GetByIdAsync(accessToken, competitionId, cancellationToken);
        if (competition is null)
        {
            Competition = null;
            ScoringCriteria = [];
            Prizes = [];
            BannerPreviewUrl = null;
            return false;
        }

        Competition = competition;
        BannerPreviewUrl = await ResolveBannerPreviewUrlAsync(
            accessToken,
            competitionId,
            competition.BannerId,
            cancellationToken);

        var criteriaTask = _competitionApiClient.GetScoringCriteriaAsync(accessToken, competitionId, cancellationToken);
        var prizesTask = _competitionApiClient.GetPrizesByCompetitionIdAsync(accessToken, competitionId, cancellationToken);
        await Task.WhenAll(criteriaTask, prizesTask);

        ScoringCriteria = criteriaTask.Result
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.CriterionCode)
            .ToList();

        Prizes = prizesTask.Result
            .OrderBy(x => x.RankFrom ?? int.MaxValue)
            .ThenBy(x => x.PrizeName)
            .ToList();

        if (!IsPendingMentorReview)
        {
            WarningMessage = "Cuộc thi đã được xử lý duyệt, các nút quyết định đã được khóa.";
        }

        return true;
    }

    private async Task<string?> ResolveBannerPreviewUrlAsync(
        string accessToken,
        Guid competitionId,
        Guid? bannerId,
        CancellationToken cancellationToken)
    {
        if (!bannerId.HasValue)
        {
            return null;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/Competition/{competitionId}/media");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var mediaItems = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<CompetitionMediaDto>>(cancellationToken);
            if (mediaItems is null)
            {
                return null;
            }

            foreach (var media in mediaItems)
            {
                if (media.MediaId == bannerId.Value && !string.IsNullOrWhiteSpace(media.Url))
                {
                    return media.Url;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Unable to resolve mentor verification banner preview. CompetitionId={CompetitionId}, BannerId={BannerId}",
                competitionId,
                bannerId);
        }

        return null;
    }

    private async Task LoadPageStateSafelyAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            await LoadPageStateAsync(accessToken, competitionId, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to refresh verification page state. CompetitionId={CompetitionId}", competitionId);
        }
    }

    private async Task<IActionResult?> EnsurePageStateLoadedAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        try
        {
            var loaded = await LoadPageStateAsync(accessToken, competitionId, cancellationToken);
            return loaded ? null : NotFound();
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildActionErrorMessage(ex, "tải dữ liệu xác thực");
            if (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound();
            }

            _logger.LogWarning(ex, "Failed to load verification data. CompetitionId={CompetitionId}", competitionId);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi tải dữ liệu xác thực.";
            _logger.LogError(ex, "Unexpected verification data load error. CompetitionId={CompetitionId}", competitionId);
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
            HttpStatusCode.Conflict => $"Không thể {actionLabel}: trạng thái đã thay đổi (409).",
            HttpStatusCode.InternalServerError => $"Không thể {actionLabel}: lỗi hệ thống (500).",
            _ => $"Không thể {actionLabel} ({(int)ex.StatusCode})."
        };
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
