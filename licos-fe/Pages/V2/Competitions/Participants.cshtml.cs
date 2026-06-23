using System.Net;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.V2.Competitions;

public sealed class ParticipantsModel(
    ICompetitionApiClient competitionApiClient,
    ILogger<ParticipantsModel> logger) : PageModel
{
    private const string RoleOrganizer = "ORGANIZER";
    private const string RoleAdmin = "ADMIN";
    private const string StatusPaused = "PAUSED";
    private const string StatusAwarding = "AWARDING";
    private const string StatusAwarded = "AWARDED";
    private const string StatusClosed = "CLOSED";
    private const string StatusCancelled = "CANCELLED";
    private const string StatusRegistered = "REGISTERED";
    private const string StatusWithdrawn = "WITHDRAWN";
    private const string StatusDisqualified = "DISQUALIFIED";
    private const byte TeamStatusDraft = 0;
    private const byte TeamStatusParticipating = 1;
    private const byte TeamStatusWaitlisted = 2;
    private const byte TeamStatusDeleted = 255;

    private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
    private readonly ILogger<ParticipantsModel> _logger = logger;

    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [TempData]
    public string? FlashSuccess { get; set; }

    [TempData]
    public string? FlashError { get; set; }

    public CompetitionResponseDto? Competition { get; private set; }

    public IReadOnlyCollection<CompetitionParticipantSummaryDto> AllParticipants { get; private set; } = [];

    public IReadOnlyCollection<TeamParticipantGroupViewModel> TeamGroups { get; private set; } = [];

    public IReadOnlyCollection<CompetitionParticipantSummaryDto> IndividualParticipants { get; private set; } = [];

    public string UserTimeZoneId { get; private set; } = "UTC";

    public string ActiveStatusFilter { get; private set; } = "ALL";

    public string? ErrorMessage { get; private set; }

    public int TotalTeams => TeamGroups.Count;

    public int TotalActiveParticipants => AllParticipants.Count(x => IsParticipantActiveStatus(x.RegistrationStatusCode));

    public int TotalParticipants => AllParticipants.Count;

    public string EffectiveStatusCode { get; private set; } = "UNKNOWN";

    public bool IsParticipantActionsEnabled { get; private set; } = true;

    public string ParticipantActionsHint { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(Guid competitionId, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        UserTimeZoneId = UserTimeZoneHelper.ResolveUserTimeZone(HttpContext);
        await LoadPageStateAsync(accessToken!, competitionId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostRemoveParticipantAsync(
        Guid competitionId,
        Guid participantId,
        string? removalTypeCode,
        string? reason,
        Guid? replacementCaptainUserId,
        CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        try
        {
            var result = await _competitionApiClient.RemoveParticipantAsync(
                accessToken!,
                competitionId,
                participantId,
                new CompetitionParticipantRemoveRequestDto
                {
                    RemovalTypeCode = TrimToNull(removalTypeCode),
                    Reason = TrimToNull(reason),
                    ReplacementCaptainUserId = replacementCaptainUserId
                },
                cancellationToken);

            var localizedStatus = ResolveStatusLabel(result.NewParticipantStatusCode);
            FlashSuccess = $"Đã cập nhật thành viên {result.Participant.DisplayName} sang trạng thái {localizedStatus}.";
        }
        catch (BackendApiException ex)
        {
            FlashError = BuildBackendErrorMessage("Loại thành viên", ex);
            _logger.LogWarning(
                ex,
                "Remove participant failed. CompetitionId={CompetitionId}, ParticipantId={ParticipantId}",
                competitionId,
                participantId);
        }
        catch (Exception ex)
        {
            FlashError = "Không thể loại thành viên do lỗi ngoài dự kiến.";
            _logger.LogError(
                ex,
                "Remove participant unexpected error. CompetitionId={CompetitionId}, ParticipantId={ParticipantId}",
                competitionId,
                participantId);
        }

        return RedirectToPage(new { competitionId });
    }

    public async Task<IActionResult> OnPostSuspendTeamAsync(
        Guid competitionId,
        Guid teamId,
        string? reason,
        CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        try
        {
            var result = await _competitionApiClient.SuspendTeamAsync(
                accessToken!,
                competitionId,
                teamId,
                new CompetitionTeamActionRequestDto { Reason = TrimToNull(reason) },
                cancellationToken);

            var localizedStatus = ResolveStatusLabel(result.ParticipantStatusApplied);
            FlashSuccess = $"Đã truất quyền thi đấu đội thành công. {result.AffectedParticipantCount} thành viên được cập nhật sang trạng thái {localizedStatus}.";
        }
        catch (BackendApiException ex)
        {
            FlashError = BuildBackendErrorMessage("Truất quyền thi đấu", ex);
            _logger.LogWarning(
                ex,
                "Suspend team failed. CompetitionId={CompetitionId}, TeamId={TeamId}",
                competitionId,
                teamId);
        }
        catch (Exception ex)
        {
            FlashError = "Không thể truất quyền thi đấu đội do lỗi ngoài dự kiến.";
            _logger.LogError(
                ex,
                "Suspend team unexpected error. CompetitionId={CompetitionId}, TeamId={TeamId}",
                competitionId,
                teamId);
        }

        return RedirectToPage(new { competitionId });
    }

    public async Task<IActionResult> OnPostRemoveTeamAsync(
        Guid competitionId,
        Guid teamId,
        string? reason,
        CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureAccess(accessToken);
        if (guard is not null)
        {
            return guard;
        }

        try
        {
            var result = await _competitionApiClient.RemoveTeamAsync(
                accessToken!,
                competitionId,
                teamId,
                new CompetitionTeamActionRequestDto { Reason = TrimToNull(reason) },
                cancellationToken);

            var localizedStatus = ResolveStatusLabel(result.ParticipantStatusApplied);
            FlashSuccess = $"Đã xử lý rút lui đội thành công. {result.AffectedParticipantCount} thành viên được cập nhật sang trạng thái {localizedStatus}.";
        }
        catch (BackendApiException ex)
        {
            FlashError = BuildBackendErrorMessage("Rút lui", ex);
            _logger.LogWarning(
                ex,
                "Remove team failed. CompetitionId={CompetitionId}, TeamId={TeamId}",
                competitionId,
                teamId);
        }
        catch (Exception ex)
        {
            FlashError = "Không thể xử lý rút lui đội do lỗi ngoài dự kiến.";
            _logger.LogError(
                ex,
                "Remove team unexpected error. CompetitionId={CompetitionId}, TeamId={TeamId}",
                competitionId,
                teamId);
        }

        return RedirectToPage(new { competitionId });
    }

    public IReadOnlyCollection<CompetitionParticipantSummaryDto> GetReplacementCaptainCandidates(
        Guid teamId,
        Guid removedUserId)
    {
        return AllParticipants
            .Where(x =>
                x.TeamId == teamId
                && x.IsActiveTeamMember
                && IsParticipantActiveStatus(x.RegistrationStatusCode)
                && x.UserId != removedUserId)
            .OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public bool IsFilterSelected(string filter)
    {
        return string.Equals(
            NormalizeStatusFilter(filter),
            ActiveStatusFilter,
            StringComparison.OrdinalIgnoreCase);
    }

    public string ResolveStatusLabel(string? statusCode)
    {
        var normalized = NormalizeParticipantStatus(statusCode);
        return normalized switch
        {
            StatusRegistered => "Đang tham gia",
            StatusWithdrawn => "Rút lui",
            StatusDisqualified => "Bị loại",
            "MIXED" => "Hỗn hợp",
            "EMPTY" => "Không có thành viên",
            _ => normalized
        };
    }

    public string ResolveStatusBadgeClass(string? statusCode)
    {
        var normalized = NormalizeParticipantStatus(statusCode);
        return normalized switch
        {
            StatusRegistered => "badge text-bg-success-subtle text-success border border-success-subtle",
            StatusWithdrawn => "badge text-bg-secondary-subtle text-secondary border border-secondary-subtle",
            StatusDisqualified => "badge text-bg-danger-subtle text-danger border border-danger-subtle",
            "MIXED" => "badge text-bg-warning-subtle text-warning-emphasis border border-warning-subtle",
            _ => "badge text-bg-light text-secondary border"
        };
    }

    private async Task LoadPageStateAsync(string accessToken, Guid competitionId, CancellationToken cancellationToken)
    {
        try
        {
            Competition = await _competitionApiClient.GetByIdAsync(accessToken, competitionId, cancellationToken);
            if (Competition is null)
            {
                ErrorMessage = "Không tìm thấy cuộc thi.";
                AllParticipants = [];
                TeamGroups = [];
                IndividualParticipants = [];
                return;
            }

            ApplyParticipantActionPolicy(Competition);

            var participants = await _competitionApiClient.GetParticipantsAsync(accessToken, competitionId, cancellationToken);
            AllParticipants = participants
                .Select(NormalizeParticipantRecord)
                .OrderBy(x => string.Equals(x.RegistrationStatusCode, StatusRegistered, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            BuildViewData(AllParticipants);
        }
        catch (BackendApiException ex)
        {
            ErrorMessage = BuildBackendErrorMessage("Tải danh sách người tham gia", ex);
            _logger.LogWarning(ex, "Load participants failed. CompetitionId={CompetitionId}", competitionId);
            TeamGroups = [];
            IndividualParticipants = [];
        }
        catch (Exception ex)
        {
            ErrorMessage = "Đã xảy ra lỗi không mong muốn khi tải dữ liệu người tham gia.";
            _logger.LogError(ex, "Load participants page unexpected error. CompetitionId={CompetitionId}", competitionId);
            TeamGroups = [];
            IndividualParticipants = [];
        }
    }

    private void BuildViewData(IReadOnlyCollection<CompetitionParticipantSummaryDto> participants)
    {
        ActiveStatusFilter = NormalizeStatusFilter(Status);
        var normalizedSearch = TrimToNull(Search);

        var filtered = participants
            .Where(x => MatchesStatusFilter(x, ActiveStatusFilter))
            .Where(x => MatchesSearch(x, normalizedSearch))
            .ToList();

        TeamGroups = filtered
            .Where(x => x.IsActiveTeamMember && x.TeamId.HasValue)
            .GroupBy(
                x => new { TeamId = x.TeamId!.Value, TeamName = x.TeamName ?? "(Không có tên đội)" },
                x => x)
            .Select(group =>
            {
                var members = group
                    .OrderByDescending(x => x.IsTeamLeader)
                    .ThenBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var hasActiveMembers = members.Any(x => IsParticipantActiveStatus(x.RegistrationStatusCode));
                var registeredAt = members.Min(x => x.RegisteredAt);
                var teamStatusCode = members
                    .Select(x => x.TeamStatusCode)
                    .FirstOrDefault(x => x.HasValue);

                if (teamStatusCode == TeamStatusDeleted)
                {
                    return null;
                }

                return new TeamParticipantGroupViewModel
                {
                    TeamId = group.Key.TeamId,
                    TeamName = group.Key.TeamName,
                    Members = members,
                    RegisteredAt = registeredAt,
                    TeamStatusCode = teamStatusCode,
                    CanSuspend = hasActiveMembers && IsParticipantActionsEnabled,
                    CanRemove = hasActiveMembers && IsParticipantActionsEnabled
                };
            })
            .Where(x => x is not null)
            .Select(x => x!)
            .OrderBy(x => x.TeamName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        IndividualParticipants = filtered
            .Where(x => !x.IsActiveTeamMember || !x.TeamId.HasValue)
            .OrderBy(x => string.Equals(x.RegistrationStatusCode, StatusRegistered, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private IActionResult? EnsureAccess(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return RedirectToLogin();
        }

        if (!UserRoleHelper.HasAnyRole(HttpContext, RoleOrganizer, RoleAdmin))
        {
            FlashError = "Chỉ organizer hoặc admin mới có quyền quản lý người tham gia.";
            return RedirectToPage("/V2/Competitions/List");
        }

        return null;
    }

    private RedirectResult RedirectToLogin()
    {
        var returnUrl = $"{Request.Path}{Request.QueryString}";
        return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
    }

    private static bool MatchesStatusFilter(CompetitionParticipantSummaryDto participant, string statusFilter)
    {
        if (string.Equals(statusFilter, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(participant.RegistrationStatusCode, statusFilter, StringComparison.OrdinalIgnoreCase);
    }

    private void ApplyParticipantActionPolicy(CompetitionResponseDto competition)
    {
        EffectiveStatusCode = GetEffectiveStatusCode(competition.StatusCode, competition.PreviousStatusCode);
        IsParticipantActionsEnabled = !IsParticipantActionLockedStatus(EffectiveStatusCode);
        ParticipantActionsHint = IsParticipantActionsEnabled
            ? string.Empty
            : "Các thao tác Loại thành viên, Truất quyền thi đấu đội và Rút lui đội chỉ khả dụng trước giai đoạn AWARDING.";
    }

    private static bool MatchesSearch(CompetitionParticipantSummaryDto participant, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return true;
        }

        return ContainsIgnoreCase(participant.DisplayName, search)
            || ContainsIgnoreCase(participant.Email, search)
            || ContainsIgnoreCase(participant.TeamName, search);
    }

    private static bool ContainsIgnoreCase(string? value, string search)
    {
        return !string.IsNullOrWhiteSpace(value)
               && value.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeStatusFilter(string? status)
    {
        var normalized = status?.Trim().ToUpperInvariant();
        return normalized is StatusRegistered or StatusWithdrawn or StatusDisqualified
            ? normalized
            : "ALL";
    }

    private static CompetitionParticipantSummaryDto NormalizeParticipantRecord(CompetitionParticipantSummaryDto participant)
    {
        return new CompetitionParticipantSummaryDto
        {
            ParticipantId = participant.ParticipantId,
            CompetitionId = participant.CompetitionId,
            UserId = participant.UserId,
            DisplayName = participant.DisplayName,
            Email = participant.Email,
            AvatarUrl = participant.AvatarUrl,
            RegistrationStatusCode = NormalizeParticipantStatus(participant.RegistrationStatusCode),
            RegisteredAt = participant.RegisteredAt,
            WithdrawnAt = participant.WithdrawnAt,
            DisqualifiedAt = participant.DisqualifiedAt,
            Notes = participant.Notes,
            TeamId = participant.TeamId,
            TeamName = participant.TeamName,
            TeamStatusCode = participant.TeamStatusCode,
            IsActiveTeamMember = participant.IsActiveTeamMember,
            IsTeamLeader = participant.IsTeamLeader
        };
    }

    private static string NormalizeParticipantStatus(string? statusCode)
    {
        if (string.Equals(statusCode, "APPROVED", StringComparison.OrdinalIgnoreCase))
        {
            return StatusRegistered;
        }

        return statusCode?.Trim().ToUpperInvariant() ?? string.Empty;
    }

    private static bool IsParticipantActiveStatus(string? statusCode)
    {
        var normalized = NormalizeParticipantStatus(statusCode);
        return string.Equals(normalized, StatusRegistered, StringComparison.OrdinalIgnoreCase);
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

    private static bool IsParticipantActionLockedStatus(string effectiveStatusCode)
    {
        return string.Equals(effectiveStatusCode, StatusAwarding, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatusCode, StatusAwarded, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatusCode, StatusClosed, StringComparison.OrdinalIgnoreCase)
            || string.Equals(effectiveStatusCode, StatusCancelled, StringComparison.OrdinalIgnoreCase);
    }

    public string ResolveTeamStatusLabel(byte? teamStatusCode)
    {
        return teamStatusCode switch
        {
            TeamStatusDraft => "Nháp",
            TeamStatusParticipating => "Đang tham gia",
            TeamStatusWaitlisted => "Chờ suất",
            TeamStatusDeleted => "Đã xóa",
            _ => "Không xác định"
        };
    }

    public string ResolveTeamStatusBadgeClass(byte? teamStatusCode)
    {
        return teamStatusCode switch
        {
            TeamStatusDraft => "badge text-bg-secondary-subtle text-secondary border border-secondary-subtle",
            TeamStatusParticipating => "badge text-bg-success-subtle text-success border border-success-subtle",
            TeamStatusWaitlisted => "badge text-bg-warning-subtle text-warning-emphasis border border-warning-subtle",
            TeamStatusDeleted => "badge text-bg-dark-subtle text-dark border border-dark-subtle",
            _ => "badge text-bg-light text-secondary border"
        };
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string BuildBackendErrorMessage(string actionName, BackendApiException ex)
    {
        return ex.StatusCode switch
        {
            HttpStatusCode.BadRequest => $"{actionName} thất bại: dữ liệu chưa hợp lệ (400).",
            HttpStatusCode.NotFound => $"{actionName} thất bại: không tìm thấy dữ liệu (404).",
            HttpStatusCode.Conflict => $"{actionName} thất bại: xung đột trạng thái/chính sách (409).",
            HttpStatusCode.InternalServerError => $"{actionName} thất bại do lỗi hệ thống (500).",
            _ => $"{actionName} thất bại ({(int)ex.StatusCode})."
        };
    }

    public sealed class TeamParticipantGroupViewModel
    {
        public Guid TeamId { get; init; }

        public string TeamName { get; init; } = string.Empty;

        public IReadOnlyCollection<CompetitionParticipantSummaryDto> Members { get; init; } = [];

        public DateTime RegisteredAt { get; init; }

        public byte? TeamStatusCode { get; init; }

        public bool CanSuspend { get; init; }

        public bool CanRemove { get; init; }
    }
}
