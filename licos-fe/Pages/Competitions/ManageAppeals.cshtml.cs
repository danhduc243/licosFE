using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Competitions;

public class ManageAppealsModel : PageModel
{
    private readonly IAppealApiClient _appealApiClient;

    public ManageAppealsModel(IAppealApiClient appealApiClient)
    {
        _appealApiClient = appealApiClient;
    }

    private const string RoleOrganizer = "ORGANIZER";

    public List<AppealCaseResponseVm> Appeals { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    // ── Search & Pagination ──
    [BindProperty(SupportsGet = true)]
    public string? SearchQuery { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageIndex { get; set; } = 1;

    public int TotalPages { get; set; }
    public const int PageSize = 10;

    public List<AppealCaseResponseVm> PagedAppeals { get; set; } = new();

    // ── Resolve form ──
    [BindProperty]
    public Guid ResolveAppealCaseId { get; set; }

    [BindProperty]
    public string ResolveActionTaken { get; set; } = "REJECTED";

    [BindProperty]
    public string ResolveResolutionSummary { get; set; } = string.Empty;

    [BindProperty]
    public string ResolveRowVersion { get; set; } = string.Empty;

    // ── Computed ──
    public int PendingCount => Appeals.Count(a =>
        a.StatusCode?.ToUpperInvariant() == "PROCESSING");

    public int ResolvedCount => Appeals.Count(a =>
        a.StatusCode?.ToUpperInvariant() is "PROCESSED" or "REJECTED");

    public int TotalCount => Appeals.Count;

    // ────────── GET ──────────
    public async Task<IActionResult> OnGetAsync()
    {
        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Auth/Login");

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
            return RedirectToPage("/Competitions/Browse");

        try
        {
            Appeals = await _appealApiClient.GetAllAppealsForOrganizerAsync(token);

            var source = Appeals.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                var q = SearchQuery.Trim().ToLowerInvariant();
                source = source.Where(a =>
                    (a.CompetitionTitle?.ToLowerInvariant().Contains(q) ?? false) ||
                    (a.RequesterEmail?.ToLowerInvariant().Contains(q) ?? false) ||
                    (a.RequesterUserName?.ToLowerInvariant().Contains(q) ?? false)
                );
            }

            var filteredCount = source.Count();
            TotalPages = (int)Math.Ceiling(filteredCount / (double)PageSize);

            if (TotalPages > 0)
            {
                if (PageIndex < 1) PageIndex = 1;
                if (PageIndex > TotalPages) PageIndex = TotalPages;
            }
            else
            {
                PageIndex = 1;
            }

            PagedAppeals = source.Skip((PageIndex - 1) * PageSize).Take(PageSize).ToList();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }

        return Page();
    }

    // ────────── POST: Resolve ──────────
    public async Task<IActionResult> OnPostResolveAsync()
    {
        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Auth/Login");

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
            return RedirectToPage("/Competitions/Browse");

        try
        {
            // If action is APPROVED (ADJUSTED_SCORE), redirect to Grade page for re-grading
            if (ResolveActionTaken == "ADJUSTED_SCORE")
            {
                // Load appeals to find the submission ID
                var appeals = await _appealApiClient.GetAllAppealsForOrganizerAsync(token);
                var appeal = appeals.FirstOrDefault(a => a.AppealCaseId == ResolveAppealCaseId);

                if (appeal == null)
                {
                    ErrorMessage = "Không tìm thấy đơn khiếu nại.";
                    return RedirectToPage();
                }

                // Redirect to Grade page - after grading, it will auto-call resolve with APPROVED
                // Pass the current FinalScore so it can be captured as OldValue before re-grading
                var returnUrl = Url.Page("/Competitions/ManageAppeals");
                var originalScore = appeal.OfficialScoreValue?.ToString("G29") ?? "";
                return Redirect($"/Organizer/Submission/Grade/{appeal.SubmissionId}?competitionId={appeal.CompetitionId}&appealCaseId={ResolveAppealCaseId}&originalFinalScore={originalScore}&returnUrl={Uri.EscapeDataString(returnUrl ?? "/Competitions/ManageAppeals")}");
            }

            // For REJECTED action, resolve directly
            var request = new ResolveAppealCaseRequest
            {
                ActionTaken = ResolveActionTaken,
                ResolutionSummary = ResolveResolutionSummary,
            };

            await _appealApiClient.ResolveAppealAsync(ResolveAppealCaseId, request, token);
            SuccessMessage = "Đã xử lý khiếu nại thành công.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Xử lý khiếu nại thất bại: {ex.Message}";
        }

        return RedirectToPage();
    }

    // ────────── Helpers ──────────
    private string? GetAccessToken() =>
        Request.Cookies["access_token"]
        ?? Request.Cookies["AccessToken"]
        ?? Request.Cookies["jwt"];

    public string GetStatusText(string statusCode) =>
        statusCode?.ToUpperInvariant() switch
        {
            "PROCESSING" => "Chờ Xử Lý",
            "PROCESSED" => "Đã Giải Quyết",
            "REJECTED" => "Từ Chối",
            _ => statusCode ?? "Không rõ"
        };

    public string GetBadgeClass(string statusCode) =>
        statusCode?.ToUpperInvariant() switch
        {
            "PROCESSING" => "badge-processing",
            "PROCESSED" => "badge-processed",
            "REJECTED" => "badge-rejected",
            _ => "badge-unknown"
        };

    public string GetRelativeTime(DateTime dateTime)
    {
        var span = DateTime.UtcNow - dateTime;
        if (span.TotalMinutes < 1) return "Vừa xong";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} phút trước";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} giờ trước";
        if (span.TotalDays < 30) return $"{(int)span.TotalDays} ngày trước";
        return licos_fe.Utilities.TimeZoneDateTimeHelper.Format(dateTime, null, "dd/MM/yyyy HH:mm");
    }
}
