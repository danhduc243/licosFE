using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Competitions;

public sealed class ReviewModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<ReviewModel> logger) : PageModel
{
    private const string RoleMentor = "MENTOR";
    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<ReviewModel> _logger = logger;

    [BindProperty]
    public string? ActionNote { get; set; }

    [BindProperty]
    public string? RejectionReason { get; set; }

    public CompetitionResponseDto? Competition { get; private set; }

    public IReadOnlyCollection<ScoringCriterionResponseDto> ScoringCriteria { get; private set; } = [];

    public string? ErrorMessage { get; private set; }

    public bool IsPendingMentorReview =>
        string.Equals(Competition?.MentorReviewStatusCode, "PENDING", StringComparison.OrdinalIgnoreCase);

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        return await LoadPageStateAsync(accessToken!, id, cancellationToken);
    }

    public async Task<IActionResult> OnPostApproveAsync(Guid id, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        try
        {
            await _competitionApiClient.MentorApproveAsync(
                accessToken!,
                id,
                new CompetitionWorkflowActionRequestDto { Note = TrimToNull(ActionNote) },
                cancellationToken);

            TempData["FlashSuccess"] = "Mentor đã phê duyệt cuộc thi.";
            return RedirectToPage("/Competitions/ReviewQueue");
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = $"Không thể phê duyệt cuộc thi ({(int)ex.StatusCode}). {ex.Message}";
            _logger.LogWarning(ex, "Mentor approve failed. CompetitionId={CompetitionId}", id);
            await LoadPageStateCoreAsync(accessToken!, id, cancellationToken);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi không mong muốn khi phê duyệt cuộc thi.";
            _logger.LogError(ex, "Mentor approve failed. CompetitionId={CompetitionId}", id);
            await LoadPageStateCoreAsync(accessToken!, id, cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostRejectAsync(Guid id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(RejectionReason))
        {
            ModelState.AddModelError(nameof(RejectionReason), "Vui lòng nhập lý do từ chối.");
        }

        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureMentorAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        if (!ModelState.IsValid)
        {
            await LoadPageStateCoreAsync(accessToken!, id, cancellationToken);
            return Page();
        }

        try
        {
            await _competitionApiClient.MentorRejectAsync(
                accessToken!,
                id,
                new CompetitionMentorRejectRequestDto { Reason = RejectionReason!.Trim() },
                cancellationToken);

            TempData["FlashSuccess"] = "Mentor đã từ chối cuộc thi.";
            return RedirectToPage("/Competitions/ReviewQueue");
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = $"Không thể từ chối cuộc thi ({(int)ex.StatusCode}). {ex.Message}";
            _logger.LogWarning(ex, "Mentor reject failed. CompetitionId={CompetitionId}", id);
            await LoadPageStateCoreAsync(accessToken!, id, cancellationToken);
            return Page();
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi không mong muốn khi từ chối cuộc thi.";
            _logger.LogError(ex, "Mentor reject failed. CompetitionId={CompetitionId}", id);
            await LoadPageStateCoreAsync(accessToken!, id, cancellationToken);
            return Page();
        }
    }

    private async Task<IActionResult> LoadPageStateAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var loaded = await LoadPageStateCoreAsync(accessToken, competitionId, cancellationToken);
        if (!loaded)
        {
            return NotFound();
        }

        return Page();
    }

    private async Task<bool> LoadPageStateCoreAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken)
    {
        var competition = await _competitionApiClient.GetByIdAsync(accessToken, competitionId, cancellationToken);
        if (competition is null)
        {
            Competition = null;
            ScoringCriteria = [];
            return false;
        }

        Competition = competition;
        ScoringCriteria = await _competitionApiClient.GetScoringCriteriaAsync(accessToken, competitionId, cancellationToken);
        return true;
    }

    private IActionResult? EnsureMentorAccess(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleMentor))
        {
            FlashError = "Chỉ mentor mới có quyền duyệt cuộc thi.";
            return RedirectToPage("/Competitions/Browse");
        }

        return null;
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
