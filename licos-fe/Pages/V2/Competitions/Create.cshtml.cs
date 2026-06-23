using System.IO;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Competitions;

public sealed class CreateModel(
    ICompetitionApiClient competitionApiClient,
    IHttpClientFactory httpClientFactory,
    ILogger<CreateModel> logger) : PageModel
{
    private const string RoleOrganizer = "ORGANIZER";
    private const long BannerMaxBytes = 2 * 1024 * 1024;
    private static readonly HashSet<string> AllowedBannerExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg"
    };
    private static readonly HashSet<string> AllowedBannerContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/jpg"
    };

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<CreateModel> _logger = logger;

    [BindProperty]
    public CompetitionOrgV2FormInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? BannerFile { get; set; }

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public IReadOnlyCollection<OrganizerJudgeCandidateDto> OrganizerJudgeCandidates { get; private set; } = [];

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        Input.InitializeDefaults(UserTimeZoneId);
        Input.TimeZoneId = UserTimeZoneId;

        await LoadOrganizerJudgeCandidatesAsync(accessToken!, cancellationToken);
        ApplyDefaultOrganizerJudgeSelection();
        return Page();
    }

    public async Task<IActionResult> OnPostSaveDraftAsync(CancellationToken cancellationToken)
    {
        return await HandleCreateFlowAsync(submitForReview: false, cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Fallback for Enter-key submit when no explicit page handler is selected.
        return await HandleCreateFlowAsync(submitForReview: false, cancellationToken);
    }

    public async Task<IActionResult> OnPostCreateAndSubmitReviewAsync(CancellationToken cancellationToken)
    {
        return await HandleCreateFlowAsync(submitForReview: true, cancellationToken);
    }

    private async Task<IActionResult> HandleCreateFlowAsync(bool submitForReview, CancellationToken cancellationToken)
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

        HydrateInputFromLegacyFormKeys();
        await EnsureOrganizerJudgeSelectionForCreateAsync(accessToken!, cancellationToken);
        ValidateBannerInputForAction(submitForReview);
        if (!ModelState.IsValid)
        {
            ErrorMessage = BuildModelStateErrorSummary();
            _logger.LogWarning(
                "V2 create rejected before API call. CompetitionCode={CompetitionCode}, SubmitForReview={SubmitForReview}, ErrorSummary={ErrorSummary}",
                Input.CompetitionCode,
                submitForReview,
                ErrorMessage);
            await LoadOrganizerJudgeCandidatesAsync(accessToken!, cancellationToken);
            ApplyDefaultOrganizerJudgeSelection();
            return Page();
        }

        CompetitionResponseDto? draft = null;

        try
        {
            draft = await _competitionApiClient.CreateDraftAsync(accessToken!, Input.ToRequest(), cancellationToken);

            if (BannerFile is not null && BannerFile.Length > 0)
            {
                var uploadedBanner = await UploadBannerAsync(accessToken!, draft.CompetitionId, BannerFile, cancellationToken);
                Input.BannerId = uploadedBanner.MediaId;
            }

            Input.VersionToken = draft.VersionToken;
            var updated = await _competitionApiClient.UpdateCompetitionConfigurationAsync(
                accessToken!,
                draft.CompetitionId,
                Input.ToConfigurationUpdateRequest(),
                cancellationToken);

            if (submitForReview)
            {
                if (!updated.BannerId.HasValue)
                {
                    FlashError = "Đã tạo nháp nhưng chưa thể gửi yêu cầu mentor duyệt vì thiếu BannerId.";
                    return RedirectToPage("/V2/Competitions/Manage", new { id = draft.CompetitionId });
                }

                await _competitionApiClient.SubmitMentorReviewAsync(
                    accessToken!,
                    draft.CompetitionId,
                    new CompetitionWorkflowActionRequestDto(),
                    cancellationToken);

                FlashSuccess = $"Đã tạo cuộc thi {draft.CompetitionCode} và gửi yêu cầu mentor duyệt thành công.";
            }
            else
            {
                FlashSuccess = $"Đã lưu nháp cuộc thi {draft.CompetitionCode} thành công.";
            }

            return RedirectToPage("/V2/Competitions/Manage", new { id = draft.CompetitionId });
        }
        catch (CompetitionConcurrencyConflictException ex)
        {
            if (draft is not null)
            {
                FlashError = "Đã tạo nháp nhưng cập nhật cấu hình bị xung đột phiên bản. Vui lòng tải lại và thử lại.";
                return RedirectToPage("/V2/Competitions/Manage", new { id = draft.CompetitionId });
            }

            ErrorMessage = "Không thể lưu cuộc thi do xung đột phiên bản. Vui lòng tải lại dữ liệu mới nhất.";
            _logger.LogWarning(ex, "V2 create flow concurrency conflict before draft persisted.");
        }
        catch (BackendApiException ex)
        {
            if (draft is not null)
            {
                FlashError = $"Đã tạo nháp nhưng bước tiếp theo thất bại: {BuildBackendErrorMessage(ex)}";
                return RedirectToPage("/V2/Competitions/Manage", new { id = draft.CompetitionId });
            }

            ErrorMessage = BuildBackendErrorMessage(ex);
            _logger.LogWarning(
                ex,
                "V2 create competition flow failed before draft persisted. StatusCode={StatusCode}",
                (int)ex.StatusCode);
        }
        catch (Exception ex)
        {
            if (draft is not null)
            {
                FlashError = "Đã tạo nháp nhưng phát sinh lỗi hệ thống ở bước xử lý tiếp theo.";
                return RedirectToPage("/V2/Competitions/Manage", new { id = draft.CompetitionId });
            }

            ErrorMessage = "Phát sinh lỗi ngoài dự kiến khi tạo cuộc thi.";
            _logger.LogError(ex, "Unexpected error in v2 create competition flow.");
        }

        await LoadOrganizerJudgeCandidatesAsync(accessToken!, cancellationToken);
        return Page();
    }

    private void HydrateInputFromLegacyFormKeys()
    {
        if (!Request.HasFormContentType)
        {
            return;
        }

        var form = Request.Form;
        var recoveredFields = new List<string>();

        void RecoverString(string fieldName, Func<string> getter, Action<string> setter, bool onlyWhenMissing = false)
        {
            var value = ReadFormField(form, fieldName);
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            var current = getter();
            if (onlyWhenMissing && !string.IsNullOrWhiteSpace(current))
            {
                return;
            }

            if (string.Equals(current, value, StringComparison.Ordinal))
            {
                return;
            }

            setter(value);
            recoveredFields.Add(fieldName);
        }

        void RecoverDateTime(string fieldName, DateTime current, Action<DateTime> setter, bool onlyWhenMissing = false)
        {
            var value = ReadFormField(form, fieldName);
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return;
            }

            if (onlyWhenMissing && current != default)
            {
                return;
            }

            if (current == parsed)
            {
                return;
            }

            setter(parsed);
            recoveredFields.Add(fieldName);
        }

        void RecoverNullableDateTime(string fieldName, DateTime? current, Action<DateTime?> setter, bool onlyWhenMissing = false)
        {
            var value = ReadFormField(form, fieldName);
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return;
            }

            if (onlyWhenMissing && current.HasValue)
            {
                return;
            }

            if (current.HasValue && current.Value == parsed)
            {
                return;
            }

            setter(parsed);
            recoveredFields.Add(fieldName);
        }

        void RecoverNullableInt(string fieldName, int? current, Action<int?> setter, bool onlyWhenMissing = false)
        {
            var value = ReadFormField(form, fieldName);
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                return;
            }

            if (onlyWhenMissing && current.HasValue)
            {
                return;
            }

            if (current.HasValue && current.Value == parsed)
            {
                return;
            }

            setter(parsed);
            recoveredFields.Add(fieldName);
        }

        RecoverString(nameof(Input.CompetitionCode), () => Input.CompetitionCode, value => Input.CompetitionCode = value, onlyWhenMissing: true);
        RecoverString(nameof(Input.Title), () => Input.Title, value => Input.Title = value, onlyWhenMissing: true);
        RecoverString(nameof(Input.SubmissionDriveUrl), () => Input.SubmissionDriveUrl, value => Input.SubmissionDriveUrl = value, onlyWhenMissing: true);
        RecoverString(nameof(Input.ParticipationModeCode), () => Input.ParticipationModeCode, value => Input.ParticipationModeCode = value);
        RecoverString(nameof(Input.EvaluationModeCode), () => Input.EvaluationModeCode, value => Input.EvaluationModeCode = value);
        RecoverString(nameof(Input.FundingSourceCode), () => Input.FundingSourceCode, value => Input.FundingSourceCode = value);
        RecoverString(nameof(Input.TimeZoneId), () => Input.TimeZoneId, value => Input.TimeZoneId = value, onlyWhenMissing: true);

        // Covers old form markup where datetime keys were sent without Input.* prefix.
        RecoverDateTime(nameof(Input.RegistrationOpenAt), Input.RegistrationOpenAt, value => Input.RegistrationOpenAt = value, onlyWhenMissing: true);
        RecoverDateTime(nameof(Input.RegistrationCloseAt), Input.RegistrationCloseAt, value => Input.RegistrationCloseAt = value, onlyWhenMissing: true);
        RecoverDateTime(nameof(Input.SubmissionOpenAt), Input.SubmissionOpenAt, value => Input.SubmissionOpenAt = value, onlyWhenMissing: true);
        RecoverDateTime(nameof(Input.SubmissionCloseAt), Input.SubmissionCloseAt, value => Input.SubmissionCloseAt = value, onlyWhenMissing: true);
        RecoverNullableDateTime(nameof(Input.VotingOpenAt), Input.VotingOpenAt, value => Input.VotingOpenAt = value, onlyWhenMissing: true);
        RecoverNullableDateTime(nameof(Input.VotingCloseAt), Input.VotingCloseAt, value => Input.VotingCloseAt = value, onlyWhenMissing: true);
        RecoverDateTime(nameof(Input.ExpectedResultsPublishedAt), Input.ExpectedResultsPublishedAt, value => Input.ExpectedResultsPublishedAt = value, onlyWhenMissing: true);
        RecoverNullableInt(nameof(Input.AppealReceptionDays), Input.AppealReceptionDays, value => Input.AppealReceptionDays = value, onlyWhenMissing: true);
        RecoverNullableInt(nameof(Input.MaxTeams), Input.MaxTeams, value => Input.MaxTeams = value, onlyWhenMissing: true);

        if (recoveredFields.Count > 0)
        {
            _logger.LogInformation(
                "Recovered create form fields from legacy/unprefixed keys: {RecoveredFields}",
                string.Join(", ", recoveredFields));
        }
    }

    private static string? ReadFormField(IFormCollection form, string fieldName)
    {
        var prefixed = form[$"Input.{fieldName}"].ToString();
        if (!string.IsNullOrWhiteSpace(prefixed))
        {
            return prefixed.Trim();
        }

        var legacy = form[fieldName].ToString();
        return string.IsNullOrWhiteSpace(legacy) ? null : legacy.Trim();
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

    private async Task LoadOrganizerJudgeCandidatesAsync(string accessToken, CancellationToken cancellationToken)
    {
        try
        {
            OrganizerJudgeCandidates = await _competitionApiClient.GetOrganizerJudgeCandidatesAsync(accessToken, cancellationToken);
        }
        catch (BackendApiException ex)
        {
            OrganizerJudgeCandidates = [];
            ErrorMessage ??= "Không tải được danh sách Organizer judge từ backend.";
            _logger.LogWarning(
                ex,
                "Unable to load organizer judge candidates on v2 create page. StatusCode={StatusCode}",
                (int)ex.StatusCode);
        }
    }

    private async Task EnsureOrganizerJudgeSelectionForCreateAsync(
        string accessToken,
        CancellationToken cancellationToken)
    {
        if (!RequiresOrganizerJudgeAssignments(Input.EvaluationModeCode))
        {
            return;
        }

        if (Input.OrganizerJudgeUserIds is { Count: > 0 })
        {
            return;
        }

        if (OrganizerJudgeCandidates.Count == 0)
        {
            await LoadOrganizerJudgeCandidatesAsync(accessToken, cancellationToken);
        }

        ApplyDefaultOrganizerJudgeSelection();
        if (Input.OrganizerJudgeUserIds.Count == 0)
        {
            ModelState.AddModelError(
                "Input.OrganizerJudgeUserIds",
                "Không tìm thấy Organizer judge ACTIVE để phân công cho chế độ chấm điểm hiện tại.");
        }
    }

    private void ApplyDefaultOrganizerJudgeSelection()
    {
        if (!RequiresOrganizerJudgeAssignments(Input.EvaluationModeCode))
        {
            return;
        }

        if (Input.OrganizerJudgeUserIds is { Count: > 0 } || OrganizerJudgeCandidates.Count == 0)
        {
            return;
        }

        if (TryGetCurrentUserId(out var currentUserId))
        {
            foreach (var candidate in OrganizerJudgeCandidates)
            {
                if (candidate.UserId != currentUserId)
                {
                    continue;
                }

                Input.OrganizerJudgeUserIds = new List<Guid> { candidate.UserId };
                return;
            }
        }

        foreach (var candidate in OrganizerJudgeCandidates)
        {
            Input.OrganizerJudgeUserIds = new List<Guid> { candidate.UserId };
            return;
        }
    }

    private static bool RequiresOrganizerJudgeAssignments(string? evaluationModeCode)
    {
        return string.Equals(evaluationModeCode, "ORGANIZER_ONLY", StringComparison.OrdinalIgnoreCase)
               || string.Equals(evaluationModeCode, "WEIGHTED", StringComparison.OrdinalIgnoreCase);
    }

    private bool TryGetCurrentUserId(out Guid userId)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");

        return Guid.TryParse(userIdClaim, out userId);
    }

    private IActionResult? EnsureOrganizerAccess(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
        {
            var currentRoles = UserRoleHelper.GetRoles(HttpContext);
            var roleText = currentRoles.Count == 0
                ? "(không đọc được role từ access_token)"
                : string.Join(", ", currentRoles);
            FlashError = $"Chỉ ORGANIZER mới có quyền tạo cuộc thi. Vai trò hiện tại: {roleText}.";
            _logger.LogWarning(
                "Create page access denied. RequiredRole={RequiredRole}, CurrentRoles={CurrentRoles}",
                RoleOrganizer,
                roleText);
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
        var apiMessage = ExtractApiMessage(ex.Message) ?? string.Empty;
        string? friendlyPolicyMessage = null;

        if (apiMessage.Contains("ORGANIZER_JUDGES_REQUIRED_FOR_SCORING", StringComparison.OrdinalIgnoreCase))
        {
            friendlyPolicyMessage = "Thiếu phân công giám khảo tổ chức hợp lệ cho chế độ chấm điểm hiện tại.";
        }
        else if (apiMessage.Contains("ORGANIZER_JUDGE_INVALID_USER", StringComparison.OrdinalIgnoreCase))
        {
            friendlyPolicyMessage = "Danh sách giám khảo tổ chức chứa người dùng không hợp lệ hoặc không còn hoạt động.";
        }
        else if (apiMessage.Contains("CREATOR_MUST_BE_ACTIVE_ORGANIZER", StringComparison.OrdinalIgnoreCase))
        {
            friendlyPolicyMessage = "Tài khoản hiện tại chưa ở trạng thái ORGANIZER hoạt động nên không thể tạo cuộc thi.";
        }

        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => friendlyPolicyMessage is null
                ? "Dữ liệu chưa hợp lệ (400). Vui lòng kiểm tra lại thông tin nhập."
                : $"Dữ liệu chưa hợp lệ (400). {friendlyPolicyMessage}",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác này.",
            HttpStatusCode.Conflict => friendlyPolicyMessage is null
                ? "Xung đột trạng thái/chính sách (409). Vui lòng tải lại và thử lại."
                : $"Xung đột trạng thái/chính sách (409). {friendlyPolicyMessage}",
            HttpStatusCode.NotFound => "Không tìm thấy dữ liệu liên quan (404).",
            HttpStatusCode.InternalServerError => "Thao tác thất bại do lỗi hệ thống (500).",
            _ => $"Thao tác thất bại ({(int)ex.StatusCode})."
        };
    }

    private void ValidateBannerInputForAction(bool submitForReview)
    {
        var hasUploadedBanner = BannerFile is { Length: > 0 };
        if (BannerFile is not null)
        {
            if (BannerFile.Length <= 0)
            {
                ModelState.AddModelError(nameof(BannerFile), "Tệp banner rỗng. Vui lòng chọn lại PNG/JPEG hợp lệ.");
            }

            if (BannerFile.Length > BannerMaxBytes)
            {
                ModelState.AddModelError(nameof(BannerFile), "Kích thước banner vượt quá 2MB.");
            }

            if (!IsAllowedBannerFile(BannerFile))
            {
                ModelState.AddModelError(nameof(BannerFile), "Banner chỉ hỗ trợ định dạng PNG hoặc JPEG.");
            }
        }

        if (submitForReview && !Input.BannerId.HasValue && !hasUploadedBanner)
        {
            ModelState.AddModelError(nameof(BannerFile), "Để gửi yêu cầu mentor duyệt, bạn phải tải lên banner PNG/JPEG hợp lệ.");
        }
    }

    private static bool IsAllowedBannerFile(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName ?? string.Empty);
        var hasAllowedExtension = !string.IsNullOrWhiteSpace(extension) && AllowedBannerExtensions.Contains(extension);
        var hasAllowedContentType = !string.IsNullOrWhiteSpace(file.ContentType)
            && AllowedBannerContentTypes.Contains(file.ContentType);

        return hasAllowedExtension || hasAllowedContentType;
    }

    private string BuildModelStateErrorSummary()
    {
        var errors = ModelState.Values
            .SelectMany(value => value.Errors)
            .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage) ? error.Exception?.Message : error.ErrorMessage)
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Select(message => message!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(6)
            .ToList();

        if (errors.Count == 0)
        {
            return "Dữ liệu chưa hợp lệ. Vui lòng kiểm tra lại các trường bắt buộc.";
        }

        return $"Dữ liệu chưa hợp lệ: {string.Join(" | ", errors)}";
    }

    private static string? ExtractApiMessage(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("message", out var messageElement))
                {
                    return messageElement.GetString();
                }

                if (doc.RootElement.TryGetProperty("Message", out var upperMessageElement))
                {
                    return upperMessageElement.GetString();
                }
            }
        }
        catch
        {
            // Ignore parsing errors and return raw content.
        }

        return raw;
    }
}
