using System.Net;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Organizer;

public sealed class DashboardModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<DashboardModel> logger) : PageModel
{
    private const string RoleOrganizer = "ORGANIZER";
    private const string StatusJudging = "JUDGING";

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<DashboardModel> _logger = logger;

    [BindProperty(SupportsGet = true)]
    public string? Filter { get; set; }

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public OrganizerDashboardDto Dashboard { get; private set; } = new();

    public IReadOnlyCollection<OrganizerDashboardCompetitionDto> FilteredCompetitions { get; private set; } = [];

    public string ActiveFilter { get; private set; } = "all";

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToPage("/Auth/Login", new { returnUrl = $"{Request.Path}{Request.QueryString}" });
        }

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
        {
            FlashError = "Chỉ organizer mới có quyền truy cập khu vực này.";
            return RedirectToPage("/V2/Competitions/List");
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        ActiveFilter = NormalizeFilter(Filter);

        try
        {
            Dashboard = await _competitionApiClient.GetOrganizerDashboardAsync(
                accessToken,
                cancellationToken);
            FilteredCompetitions = ApplyFilter(Dashboard.Competitions, ActiveFilter);
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildBackendErrorMessage(ex);
            _logger.LogWarning(ex, "Failed to load organizer dashboard.");
            Dashboard = new OrganizerDashboardDto();
            FilteredCompetitions = [];
        }
        catch (Exception ex)
        {
            ErrorMessage = "Không thể tải dữ liệu bảng điều khiển do lỗi ngoài dự kiến.";
            _logger.LogError(ex, "Unexpected failure on organizer dashboard.");
            Dashboard = new OrganizerDashboardDto();
            FilteredCompetitions = [];
        }

        return Page();
    }

    public string ResolveFilterLabel()
    {
        return ActiveFilter switch
        {
            "draft" => "Nháp",
            "ongoing" => "Đang diễn ra",
            "completed" => "Hoàn thành",
            _ => "Tất cả"
        };
    }

    public bool IsFilter(string value)
    {
        return string.Equals(
            ActiveFilter,
            NormalizeFilter(value),
            StringComparison.OrdinalIgnoreCase);
    }

    public string ResolveGroupLabel(OrganizerDashboardCompetitionDto competition)
    {
        return competition.Group switch
        {
            "draft" => "Nháp",
            "ongoing" => "Đang diễn ra",
            "completed" => "Hoàn thành",
            _ => "Nháp"
        };
    }

    public string ResolveGroupBadgeClass(OrganizerDashboardCompetitionDto competition)
    {
        return competition.Group switch
        {
            "draft" => "badge bg-warning text-dark",
            "ongoing" => "badge bg-success text-white",
            "completed" => "badge bg-secondary text-white",
            _ => "badge bg-light text-dark border"
        };
    }

    public string ResolveActionLabel(OrganizerDashboardCompetitionDto competition)
    {
        if (IsJudgeOnlyCompetition(competition))
        {
            return IsJudgingStatus(competition.StatusCode)
                ? "Chấm điểm submissions"
                : "Chưa đến giai đoạn chấm điểm";
        }

        return string.Equals(competition.Group, "draft", StringComparison.OrdinalIgnoreCase)
            ? "Tiếp tục thiết lập"
            : "Quản lý";
    }

    public string ResolveActionLink(OrganizerDashboardCompetitionDto competition)
    {
        if (IsJudgeOnlyCompetition(competition))
        {
            return IsJudgingStatus(competition.StatusCode)
                ? $"/Organizer/Submission/List/{competition.CompetitionId}"
                : string.Empty;
        }

        return string.Equals(competition.Group, "draft", StringComparison.OrdinalIgnoreCase)
            ? $"/V2/Competitions/Manage/{competition.CompetitionId}/Settings"
            : $"/V2/Competitions/Manage/{competition.CompetitionId}";
    }

    public bool IsActionEnabled(OrganizerDashboardCompetitionDto competition)
    {
        return !IsJudgeOnlyCompetition(competition) || IsJudgingStatus(competition.StatusCode);
    }

    public string? ResolveActionHint(OrganizerDashboardCompetitionDto competition)
    {
        if (IsJudgeOnlyCompetition(competition) && !IsJudgingStatus(competition.StatusCode))
        {
            return "Chỉ khả dụng ở giai đoạn JUDGING.";
        }

        return null;
    }

    public string ResolveRoleBadgeLabel(OrganizerDashboardCompetitionDto competition)
    {
        if (competition.IsCreator)
        {
            return "Chủ trì";
        }

        if (competition.IsAssignedJudge)
        {
            return "Judge";
        }

        return "Không xác định";
    }

    public string ResolveRoleBadgeClass(OrganizerDashboardCompetitionDto competition)
    {
        if (competition.IsCreator)
        {
            return "badge bg-primary text-white";
        }

        if (competition.IsAssignedJudge)
        {
            return "badge bg-info text-dark";
        }

        return "badge bg-light text-dark border";
    }

    private static IReadOnlyCollection<OrganizerDashboardCompetitionDto> ApplyFilter(
        IReadOnlyCollection<OrganizerDashboardCompetitionDto> competitions,
        string filter)
    {
        if (competitions.Count == 0)
        {
            return [];
        }

        var filtered = string.Equals(filter, "all", StringComparison.OrdinalIgnoreCase)
            ? competitions
            : competitions.Where(competition =>
                string.Equals(competition.Group, filter, StringComparison.OrdinalIgnoreCase));

        return filtered
            .OrderByDescending(competition => competition.CreatedAt)
            .ThenBy(competition => competition.CompetitionCode, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string NormalizeFilter(string? filter)
    {
        var normalized = filter?.Trim().ToLowerInvariant();
        return normalized is "draft" or "ongoing" or "completed"
            ? normalized
            : "all";
    }

    private static bool IsJudgeOnlyCompetition(OrganizerDashboardCompetitionDto competition)
    {
        return !competition.IsCreator && competition.IsAssignedJudge;
    }

    private static bool IsJudgingStatus(string? statusCode)
    {
        return string.Equals(statusCode, StatusJudging, StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildBackendErrorMessage(BackendApiException ex)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Không thể tải bảng điều khiển vì dữ liệu yêu cầu chưa hợp lệ (400).",
            HttpStatusCode.Unauthorized => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
            HttpStatusCode.Forbidden => "Bạn không có quyền truy cập bảng điều khiển Organizer.",
            HttpStatusCode.NotFound => "Không tìm thấy dữ liệu bảng điều khiển (404).",
            HttpStatusCode.Conflict => "Không thể tải bảng điều khiển do xung đột trạng thái hiện tại (409).",
            HttpStatusCode.InternalServerError => "Không thể tải bảng điều khiển do lỗi hệ thống (500).",
            _ => $"Không thể tải bảng điều khiển ({(int)ex.StatusCode})."
        };
    }
}
