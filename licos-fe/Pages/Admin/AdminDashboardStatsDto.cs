namespace licos_fe.Pages.Admin;

public sealed class AdminDashboardStatsDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public AdminDashboardSummaryDto Summary { get; init; } = new();

    public IReadOnlyCollection<AdminDashboardStatusCountDto> UserStatusBreakdown { get; init; } = [];

    public IReadOnlyCollection<AdminDashboardStatusCountDto> CompetitionStatusBreakdown { get; init; } = [];

    public IReadOnlyCollection<AdminDashboardWeeklyTrendDto> WeeklyTrend { get; init; } = [];

    public IReadOnlyCollection<AdminDashboardTopCompetitionDto> TopCompetitions { get; init; } = [];
}

public sealed class AdminDashboardSummaryDto
{
    public int TotalUsers { get; init; }

    public int ActiveUsers { get; init; }

    public int PendingUsers { get; init; }

    public int ProhibitedUsers { get; init; }

    public int TotalCompetitions { get; init; }

    public int TotalSubmissions { get; init; }

    public int OpenAppeals { get; init; }

    public int PendingMentorReviews { get; init; }
}

public sealed class AdminDashboardStatusCountDto
{
    public string Status { get; init; } = string.Empty;

    public int Count { get; init; }
}

public sealed class AdminDashboardWeeklyTrendDto
{
    public DateTime WeekStartUtc { get; init; }

    public DateTime WeekEndUtc { get; init; }

    public int NewUsers { get; init; }

    public int NewCompetitions { get; init; }
}

public sealed class AdminDashboardTopCompetitionDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public int SubmissionCount { get; init; }

    public int ParticipantCount { get; init; }
}
