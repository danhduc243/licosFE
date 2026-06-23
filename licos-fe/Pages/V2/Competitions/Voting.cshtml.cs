using System.Net;
using System.Text.Json;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using licos_fe.DTOs.ScoreFinalize;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Competitions;

public sealed class VotingModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<VotingModel> logger) : PageModel
{
    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<VotingModel> _logger = logger;

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public CompetitionVotingListDto? VotingData { get; private set; }

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public int LikedByCurrentUserCount => VotingData?.Submissions.Count(x => x.IsLikedByCurrentUser) ?? 0;

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);

        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        try
        {
            VotingData = await _competitionApiClient.GetCompetitionVotingSubmissionsAsync(
                accessToken,
                id,
                cancellationToken);
        }
        catch (BackendApiException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToLogin();
            }

            ErrorMessage = BuildLoadErrorMessage(ex);
            _logger.LogWarning(
                ex,
                "Load V2 voting page failed. CompetitionId={CompetitionId}, StatusCode={StatusCode}",
                id,
                (int)ex.StatusCode);
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi ngoài dự kiến khi tải dữ liệu bình chọn.";
            _logger.LogError(ex, "Unexpected error on v2 voting page. CompetitionId={CompetitionId}", id);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostVoteAsync(
        Guid id,
        Guid submissionId,
        string? action,
        CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        try
        {
            var result = await _competitionApiClient.VoteSubmissionAsync(
                accessToken,
                submissionId,
                new VoteSubmissionRequestApiDto
                {
                    Action = string.IsNullOrWhiteSpace(action)
                        ? "TOGGLE"
                        : action.Trim().ToUpperInvariant()
                },
                cancellationToken);

            FlashSuccess = result.IsLiked
                ? "Đã ghi nhận lượt thích thành công."
                : "Đã bỏ thích bài nộp thành công.";
        }
        catch (BackendApiException ex)
        {
            if (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                return RedirectToLogin();
            }

            FlashError = BuildVoteErrorMessage(ex);
            _logger.LogWarning(
                ex,
                "Vote submission failed on V2 voting page. CompetitionId={CompetitionId}, SubmissionId={SubmissionId}, StatusCode={StatusCode}",
                id,
                submissionId,
                (int)ex.StatusCode);
        }
        catch (Exception ex)
        {
            FlashError = "Đã xảy ra lỗi ngoài dự kiến khi gửi bình chọn.";
            _logger.LogError(
                ex,
                "Unexpected vote submission error on V2 voting page. CompetitionId={CompetitionId}, SubmissionId={SubmissionId}",
                id,
                submissionId);
        }

        return RedirectToPage(new { id });
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static string BuildLoadErrorMessage(BackendApiException ex)
    {
        if (!string.IsNullOrWhiteSpace(ex.Message))
        {
            try
            {
                var apiError = JsonSerializer.Deserialize<ApiErrorDto>(ex.Message, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (apiError != null && !string.IsNullOrWhiteSpace(apiError.Message))
                {
                    return apiError.Message;
                }
            }
            catch
            {
                // Fallback
            }
        }

        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Không thể tải dữ liệu bình chọn vì yêu cầu chưa hợp lệ (400).",
            HttpStatusCode.Forbidden => "Bạn không có quyền truy cập khu vực bình chọn này.",
            HttpStatusCode.NotFound => "Không tìm thấy cuộc thi hoặc dữ liệu bình chọn (404).",
            HttpStatusCode.Conflict => "Dữ liệu bình chọn hiện không khả dụng do xung đột trạng thái/chính sách (409).",
            HttpStatusCode.InternalServerError => "Không thể tải dữ liệu bình chọn do lỗi hệ thống (500).",
            _ => $"Không thể tải dữ liệu bình chọn ({(int)ex.StatusCode})."
        };
    }

    private static string BuildVoteErrorMessage(BackendApiException ex)
    {
        if (!string.IsNullOrWhiteSpace(ex.Message))
        {
            try
            {
                var apiError = JsonSerializer.Deserialize<ApiErrorDto>(ex.Message, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (apiError != null && !string.IsNullOrWhiteSpace(apiError.Message))
                {
                    return apiError.Message;
                }
            }
            catch
            {
                // If it's not a valid JSON or doesn't match ApiErrorDto, fall back to status code switch
            }
        }

        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Yêu cầu bình chọn chưa hợp lệ (400).",
            HttpStatusCode.Forbidden => "Bạn không có quyền thực hiện thao tác bình chọn này.",
            HttpStatusCode.NotFound => "Không tìm thấy bài nộp hoặc cuộc thi (404).",
            HttpStatusCode.Conflict => "Không thể bình chọn do chính sách/trạng thái hiện tại (409).",
            HttpStatusCode.InternalServerError => "Bình chọn thất bại do lỗi hệ thống (500).",
            _ => $"Bình chọn thất bại ({(int)ex.StatusCode})."
        };
    }
}
