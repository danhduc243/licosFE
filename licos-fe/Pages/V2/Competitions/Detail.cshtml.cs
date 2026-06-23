using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Competitions;

public sealed class DetailModel(
    ICompetitionApiClient competitionApiClient,
    IHttpClientFactory httpClientFactory,
    ILogger<DetailModel> logger) : PageModel
{
    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<DetailModel> _logger = logger;

    public const int CommentBodyMaxLength = 2000;
    private const string StatusClosed = "CLOSED";
    private const string StatusCancelled = "CANCELLED";

    [BindProperty]
    public string? CommentBody { get; set; }

    public AuthCompetitionDetailDto? Competition { get; private set; }

    public IReadOnlyCollection<CompetitionCommentDto> Comments { get; private set; } = [];
    public IReadOnlyCollection<PrizeDto> Prizes { get; private set; } = [];

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public bool CanPostComment =>
        Competition is not null
        && Competition.IsUserRegistered
        && !string.Equals(Competition.StatusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
        && !string.Equals(Competition.StatusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase);

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        return await LoadAsync(id, cancellationToken);
    }

    public async Task<IActionResult> OnPostCommentAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        var normalizedBody = string.IsNullOrWhiteSpace(CommentBody) ? null : CommentBody.Trim();
        if (normalizedBody is null)
        {
            TempData["ErrorMessage"] = "Nội dung bình luận là bắt buộc.";
            return RedirectToPage(new { id });
        }

        if (normalizedBody.Length > CommentBodyMaxLength)
        {
            TempData["ErrorMessage"] = $"Nội dung bình luận không được vượt quá {CommentBodyMaxLength} ký tự.";
            return RedirectToPage(new { id });
        }

        try
        {
            await _competitionApiClient.CreateCompetitionCommentAsync(
                accessToken,
                id,
                new CompetitionCommentCreateRequestDto
                {
                    Body = normalizedBody
                },
                cancellationToken);

            TempData["SuccessMessage"] = "Đăng bình luận thành công.";
        }
        catch (BackendApiException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToLogin();
            }

            TempData["ErrorMessage"] = BuildCommentErrorMessage(ex);
            _logger.LogWarning(
                ex,
                "Post comment failed. CompetitionId={CompetitionId}, StatusCode={StatusCode}",
                id,
                (int)ex.StatusCode);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Đã xảy ra lỗi ngoài dự kiến khi đăng bình luận.";
            _logger.LogError(ex, "Unexpected error while posting competition comment. CompetitionId={CompetitionId}", id);
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRegisterAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        try
        {
            var client = BuildAuthenticatedClient(accessToken);
            using var response = await client.PostAsync($"/api/Participant/{id}/register", content: null, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Đăng ký tham gia thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = BuildHttpOperationErrorMessage(response.StatusCode, "đăng ký tham gia");
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Đã xảy ra lỗi ngoài dự kiến khi đăng ký tham gia.";
            _logger.LogError(ex, "Registration request failed. CompetitionId={CompetitionId}", id);
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostUnregisterAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        try
        {
            var client = BuildAuthenticatedClient(accessToken);
            using var response = await client.PostAsync($"/api/Participant/{id}/unregister", content: null, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Hủy đăng ký thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = BuildHttpOperationErrorMessage(response.StatusCode, "hủy đăng ký");
            }
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = "Đã xảy ra lỗi ngoài dự kiến khi hủy đăng ký.";
            _logger.LogError(ex, "Unregister request failed. CompetitionId={CompetitionId}", id);
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCreateTeamAsync(Guid id, string teamName, string? teamDesc, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (string.IsNullOrWhiteSpace(teamName))
        {
            TempData["GlobalError"] = "Tên đội là bắt buộc.";
            return RedirectToPage(new { id });
        }

        try
        {
            var client = BuildAuthenticatedClient(accessToken);
            var submitData = new { competitionId = id, teamName, description = teamDesc };
            using var response = await client.PostAsJsonAsync("/api/team", submitData, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadFromJsonAsync<System.Text.Json.Nodes.JsonNode>(cancellationToken: cancellationToken);
                var newTeamId = json?["teamId"]?.ToString() ?? json?["id"]?.ToString();
                TempData["GlobalSuccess"] = "Tạo đội thành công!";
                
                if (!string.IsNullOrEmpty(newTeamId))
                {
                    return RedirectToPage("/TeamManagement/Dashboard", new { id = newTeamId });
                }
                return RedirectToPage("/TeamManagement/Dashboard");
            }

            TempData["GlobalError"] = BuildHttpOperationErrorMessage(response.StatusCode, "tạo đội");
        }
        catch (Exception ex)
        {
            TempData["GlobalError"] = "Đã xảy ra lỗi ngoài dự kiến khi tạo đội.";
            _logger.LogError(ex, "Create team request failed. CompetitionId={CompetitionId}", id);
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRespondInviteAsync(Guid teamId, byte state, Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        try
        {
            var client = BuildAuthenticatedClient(accessToken);
            var payload = new { state = state };
            using var response = await client.PostAsJsonAsync($"/api/team/invites/{teamId}/respond", payload, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                TempData["GlobalSuccess"] = state == 1 ? "Đã chấp nhận lời mời vào đội." : "Đã từ chối lời mời vào đội.";
                if (state == 1)
                {
                    return RedirectToPage("/TeamManagement/Dashboard", new { id = teamId });
                }
            }
            else
            {
                TempData["GlobalError"] = BuildHttpOperationErrorMessage(response.StatusCode, "phản hồi lời mời vào đội");
            }
        }
        catch (Exception ex)
        {
            TempData["GlobalError"] = "Đã xảy ra lỗi ngoài dự kiến khi phản hồi lời mời vào đội.";
            _logger.LogError(ex, "Respond invite request failed. TeamId={TeamId}", teamId);
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostChatAsync(Guid competitionId)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }
        try
        {
            var client = BuildAuthenticatedClient(accessToken);

            var response = await client.PostAsync($"/api/chat/private/{competitionId}", null);

            if (!response.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = BuildHttpOperationErrorMessage(response.StatusCode, "tạo hội thoại với ban tổ chức");
                return RedirectToPage(new { id = competitionId });
            }

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();
            var conversationId = json.GetProperty("conversationId").GetString();

            if (string.IsNullOrEmpty(conversationId))
            {
                TempData["ErrorMessage"] = "Không lấy được conversationId.";
                return RedirectToPage(new { id = competitionId });
            }

            return RedirectToPage("/Chat/Index", new { conversationId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Chat create failed");
            TempData["ErrorMessage"] = "Không thể tạo cuộc hội thoại.";
            return RedirectToPage(new { id = competitionId });
        }
    }

    private async Task<IActionResult> LoadAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        try
        {
            Competition = await _competitionApiClient.GetAuthCompetitionDetailAsync(accessToken, id, cancellationToken);
            if (Competition is null)
            {
                return NotFound();
            }

            Comments = await _competitionApiClient.GetCompetitionCommentsAsync(accessToken, id, cancellationToken);
            Prizes = await _competitionApiClient.GetPrizesByCompetitionIdAsync(accessToken, id, cancellationToken);
        }
        catch (BackendApiException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToLogin();
            }

            if (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                ErrorMessage = "Bạn không có quyền truy cập cuộc thi này.";
                return Page();
            }

            ErrorMessage = BuildHttpOperationErrorMessage(ex.StatusCode, "tải chi tiết cuộc thi");
            _logger.LogWarning(ex, "Failed to load v2 competition detail page. CompetitionId={CompetitionId}", id);
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi tải chi tiết cuộc thi.";
            _logger.LogError(ex, "Unexpected error on v2 competition detail page. CompetitionId={CompetitionId}", id);
        }

        return Page();
    }

    private RedirectToPageResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return RedirectToPage("/Auth/Login", new { returnUrl });
    }

    private HttpClient BuildAuthenticatedClient(string accessToken)
    {
        var client = _httpClientFactory.CreateClient("BackendAPI");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    private static string BuildCommentErrorMessage(BackendApiException ex)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Nội dung bình luận chưa hợp lệ (400).",
            HttpStatusCode.Forbidden => "Bạn cần tham gia cuộc thi trước khi đăng bình luận (403).",
            HttpStatusCode.Conflict => "Không thể bình luận ở trạng thái cuộc thi hiện tại (409).",
            HttpStatusCode.NotFound => "Không tìm thấy cuộc thi (404).",
            HttpStatusCode.InternalServerError => "Không thể đăng bình luận do lỗi hệ thống (500).",
            _ => $"Không thể đăng bình luận ({(int)ex.StatusCode})."
        };
    }

    private static string BuildHttpOperationErrorMessage(HttpStatusCode statusCode, string actionLabel)
    {
        return statusCode switch
        {
            HttpStatusCode.BadRequest => $"Không thể {actionLabel}: dữ liệu chưa hợp lệ (400).",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => $"Không thể {actionLabel}: bạn không có quyền thực hiện thao tác này (403).",
            HttpStatusCode.NotFound => $"Không thể {actionLabel}: không tìm thấy dữ liệu liên quan (404).",
            HttpStatusCode.Conflict => $"Không thể {actionLabel}: xung đột trạng thái/chính sách (409).",
            HttpStatusCode.InternalServerError => $"Không thể {actionLabel}: lỗi hệ thống (500).",
            _ => $"Không thể {actionLabel} ({(int)statusCode})."
        };
    }

}
