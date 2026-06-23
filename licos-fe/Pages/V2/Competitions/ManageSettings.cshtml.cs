using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Competitions;

public sealed class ManageSettingsModel(
    ICompetitionApiClient competitionApiClient,
    IHttpClientFactory httpClientFactory,
    ILogger<ManageSettingsModel> logger) : PageModel
{
    private const string RoleOrganizer = "ORGANIZER";
    private const string StatusDraft = "DRAFT";
    private const string StatusPaused = "PAUSED";

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<ManageSettingsModel> _logger = logger;

    [BindProperty]
    public CompetitionOrgV2FormInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? BannerFile { get; set; }

    [BindProperty]
    public string? ActionNote { get; set; }

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public CompetitionResponseDto? Competition { get; private set; }

    public IReadOnlyCollection<OrganizerJudgeCandidateDto> OrganizerJudgeCandidates { get; private set; } = [];

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public string? CurrentBannerPreviewUrl { get; private set; }

    public bool IsParticipationModeEditable { get; private set; } = true;

    public bool IsSubmitReviewEnabled { get; private set; }

    public string SubmitReviewHint { get; private set; } =
        "Chỉ có thể gửi yêu cầu mentor duyệt khi trạng thái hiện tại là DRAFT.";

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        var loaded = await LoadStateAsync(accessToken!, id, preserveInput: false, cancellationToken);
        if (!loaded)
        {
            return NotFound();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        if (string.IsNullOrWhiteSpace(Input.TimeZoneId))
        {
            Input.TimeZoneId = UserTimeZoneId;
        }

        if (!ModelState.IsValid)
        {
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }

        try
        {
            var updated = await PersistConfigurationAsync(accessToken!, id, cancellationToken);
            FlashSuccess = $"Đã lưu cấu hình cuộc thi {updated.CompetitionCode}.";
            return RedirectToPage(new { id });
        }
        catch (CompetitionConcurrencyConflictException ex)
        {
            ErrorMessage = BuildConcurrencyMessage(ex);
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildBackendErrorMessage(ex);
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Phát sinh lỗi ngoài dự kiến khi lưu cấu hình.";
            _logger.LogError(ex, "Unexpected error while saving competition settings. CompetitionId={CompetitionId}", id);
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostSubmitReviewAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        if (string.IsNullOrWhiteSpace(Input.TimeZoneId))
        {
            Input.TimeZoneId = UserTimeZoneId;
        }

        if (!ModelState.IsValid)
        {
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }

        var currentCompetition = await _competitionApiClient.GetByIdAsync(accessToken!, id, cancellationToken);
        if (currentCompetition is null)
        {
            FlashError = "Không tìm thấy cuộc thi để gửi yêu cầu mentor duyệt.";
            return RedirectToPage("/V2/Competitions/List");
        }

        if (!string.Equals(currentCompetition.StatusCode, StatusDraft, StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "Chỉ có thể gửi yêu cầu mentor duyệt khi trạng thái hiện tại là DRAFT.";
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }

        try
        {
            var updated = await PersistConfigurationAsync(accessToken!, id, cancellationToken);
            if (!updated.BannerId.HasValue)
            {
                ErrorMessage = "Thiếu BannerId nên chưa thể gửi yêu cầu mentor duyệt.";
                await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
                return Page();
            }

            await _competitionApiClient.SubmitMentorReviewAsync(
                accessToken!,
                id,
                new CompetitionWorkflowActionRequestDto { Note = TrimToNull(ActionNote) },
                cancellationToken);

            FlashSuccess = "Đã gửi yêu cầu mentor duyệt thành công.";
            return RedirectToPage(new { id });
        }
        catch (CompetitionConcurrencyConflictException ex)
        {
            ErrorMessage = BuildConcurrencyMessage(ex);
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildBackendErrorMessage(ex);
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Phát sinh lỗi ngoài dự kiến khi gửi yêu cầu mentor duyệt.";
            _logger.LogError(ex, "Unexpected error while submitting mentor review from settings page. CompetitionId={CompetitionId}", id);
            await LoadStateAsync(accessToken!, id, preserveInput: true, cancellationToken);
            return Page();
        }
    }

    private async Task<CompetitionResponseDto> PersistConfigurationAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        if (BannerFile is not null && BannerFile.Length > 0)
        {
            var uploaded = await UploadBannerAsync(accessToken, competitionId, BannerFile, cancellationToken);
            Input.BannerId = uploaded.MediaId;
            CurrentBannerPreviewUrl = uploaded.Url;
        }

        var updated = await _competitionApiClient.UpdateCompetitionConfigurationAsync(
            accessToken,
            competitionId,
            Input.ToConfigurationUpdateRequest(),
            cancellationToken);

        Input.VersionToken = updated.VersionToken;
        return updated;
    }

    private async Task<bool> LoadStateAsync(
        string accessToken,
        Guid competitionId,
        bool preserveInput,
        CancellationToken cancellationToken)
    {
        Competition = await _competitionApiClient.GetByIdAsync(accessToken, competitionId, cancellationToken);
        if (Competition is null)
        {
            return false;
        }

        IsParticipationModeEditable = IsParticipationModeEditableByPolicy(
            Competition.StatusCode,
            Competition.PreviousStatusCode);
        ApplySubmitReviewState(Competition.StatusCode);

        var criteria = await _competitionApiClient.GetScoringCriteriaAsync(accessToken, competitionId, cancellationToken);
        await LoadOrganizerJudgeCandidatesAsync(accessToken, cancellationToken);

        if (!preserveInput)
        {
            Input = CompetitionOrgV2FormInput.FromCompetition(Competition, criteria, UserTimeZoneId);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(Input.TimeZoneId))
            {
                Input.TimeZoneId = UserTimeZoneId;
            }

            Input.VersionToken ??= Competition.VersionToken;
            Input.BannerId ??= Competition.BannerId;
        }

        CurrentBannerPreviewUrl = await ResolveBannerPreviewUrlAsync(
            accessToken,
            competitionId,
            Input.BannerId,
            cancellationToken);

        return true;
    }

    private void ApplySubmitReviewState(string? statusCode)
    {
        IsSubmitReviewEnabled = string.Equals(statusCode, StatusDraft, StringComparison.OrdinalIgnoreCase);
        SubmitReviewHint = IsSubmitReviewEnabled
            ? string.Empty
            : "Chỉ có thể gửi yêu cầu mentor duyệt khi trạng thái hiện tại là DRAFT.";
    }

    private async Task<CompetitionMediaDto> UploadBannerAsync(
        string accessToken,
        Guid competitionId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient("BackendAPI");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/Competition/{competitionId}/media?type=GALLERY_IMAGE");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        await using var stream = file.OpenReadStream();
        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(stream);
        if (!string.IsNullOrWhiteSpace(file.ContentType))
        {
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
        }

        content.Add(streamContent, "file", file.FileName);
        request.Content = content;

        using var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new BackendApiException(
                response.StatusCode,
                response.StatusCode switch
                {
                    HttpStatusCode.BadRequest => "Tải banner thất bại do tệp không hợp lệ (400).",
                    HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn khi tải banner (401).",
                    HttpStatusCode.Forbidden => "Bạn không có quyền tải banner cho cuộc thi này (403).",
                    HttpStatusCode.NotFound => "Không tìm thấy cuộc thi để tải banner (404).",
                    HttpStatusCode.Conflict => "Xung đột trạng thái khi tải banner (409).",
                    HttpStatusCode.InternalServerError => "Tải banner thất bại do lỗi hệ thống (500).",
                    _ => $"Tải banner thất bại ({(int)response.StatusCode})."
                });
        }

        var payload = await response.Content.ReadFromJsonAsync<CompetitionMediaDto>(cancellationToken);
        if (payload is null || payload.MediaId == Guid.Empty)
        {
            throw new InvalidOperationException("Tải banner thành công nhưng phản hồi API rỗng.");
        }

        return payload;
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
                "Unable to resolve banner preview URL. CompetitionId={CompetitionId}, BannerId={BannerId}",
                competitionId,
                bannerId);
        }

        return null;
    }

    private async Task LoadOrganizerJudgeCandidatesAsync(string accessToken, CancellationToken cancellationToken)
    {
        try
        {
            OrganizerJudgeCandidates = await _competitionApiClient.GetOrganizerJudgeCandidatesAsync(accessToken, cancellationToken);
        }
        catch (BackendApiException ex)
        {
            OrganizerJudgeCandidates = [];
            _logger.LogWarning(
                ex,
                "Unable to load organizer judge candidates on settings page. StatusCode={StatusCode}",
                (int)ex.StatusCode);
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
            FlashError = "Chỉ ORGANIZER mới có quyền chỉnh cấu hình cuộc thi.";
            return RedirectToPage("/V2/Competitions/List");
        }

        return null;
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static string BuildBackendErrorMessage(BackendApiException ex)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Dữ liệu chưa hợp lệ (400). Vui lòng kiểm tra lại thông tin nhập.",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => "Bạn không có quyền chỉnh cấu hình cuộc thi này (403).",
            HttpStatusCode.NotFound => "Không tìm thấy cuộc thi hoặc dữ liệu liên quan (404).",
            HttpStatusCode.Conflict => "Xung đột trạng thái/chính sách (409). Vui lòng tải lại và thử lại.",
            HttpStatusCode.InternalServerError => "Lưu cấu hình thất bại do lỗi hệ thống (500).",
            _ => $"Thao tác thất bại ({(int)ex.StatusCode})."
        };
    }

    private static string BuildConcurrencyMessage(CompetitionConcurrencyConflictException ex)
    {
        var timestampHint = ex.CurrentUpdatedAt.HasValue
            ? $" Phiên bản mới nhất tại {ex.CurrentUpdatedAt.Value:yyyy-MM-dd HH:mm:ss} UTC."
            : string.Empty;

        return $"Xung đột phiên bản khi cập nhật cấu hình.{timestampHint}";
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool IsParticipationModeEditableByPolicy(string? statusCode, string? previousStatusCode)
    {
        var effectiveStatus = ResolveEffectiveStatus(statusCode, previousStatusCode);
        return string.Equals(effectiveStatus, StatusDraft, StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveEffectiveStatus(string? statusCode, string? previousStatusCode)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(statusCode)
            ? string.Empty
            : statusCode.Trim().ToUpperInvariant();

        if (string.Equals(normalizedStatus, StatusPaused, StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(previousStatusCode)
                ? normalizedStatus
                : previousStatusCode.Trim().ToUpperInvariant();
        }

        return normalizedStatus;
    }
}
