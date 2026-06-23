namespace licos_fe.Pages.Admin;

public sealed class AdminCompetitionStatusDemoListDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public IReadOnlyCollection<AdminCompetitionStatusDemoItemDto> Items { get; init; } = [];
}

public sealed class AdminCompetitionStatusDemoItemDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public string? MentorReviewStatusCode { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime ExpectedResultsPublishedAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public int? AppealReceptionDays { get; init; }

    public bool IsSupportedForAdvanceDemo { get; init; }

    public bool IsActionBlocked { get; init; }

    public string? BlockingReason { get; init; }

    public string? NextRuleCode { get; init; }

    public string? NextStatusCode { get; init; }

    public DateTime? NextThresholdUtc { get; init; }

    public long PreviewShiftSeconds { get; init; }

    public string PreviewNote { get; init; } = string.Empty;
}

public sealed class AdminCompetitionStatusAdvanceResponseDto
{
    public Guid CompetitionId { get; init; }

    public string PreviousStatusCode { get; init; } = string.Empty;

    public string CurrentStatusCode { get; init; } = string.Empty;

    public string? NextRuleCode { get; init; }

    public string? NextStatusCode { get; init; }

    public DateTime? NextThresholdUtc { get; init; }

    public long AppliedShiftSeconds { get; init; }

    public DateTime ExecutedAtUtc { get; init; }

    public AdminCompetitionStatusDemoTimelineSnapshotDto TimelineBefore { get; init; } = new();

    public AdminCompetitionStatusDemoTimelineSnapshotDto TimelineAfter { get; init; } = new();

    public AdminCompetitionStatusUpdateSummaryDto UpdateSummary { get; init; } = new();
}

public sealed class AdminCompetitionStatusDemoTimelineSnapshotDto
{
    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime ExpectedResultsPublishedAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }
}

public sealed class AdminCompetitionStatusUpdateSummaryDto
{
    public DateTime EvaluatedAtUtc { get; init; }

    public int EvaluatedCount { get; init; }

    public int TransitionedCount { get; init; }

    public int WarningCount { get; init; }

    public IReadOnlyCollection<AdminCompetitionStatusUpdateDetailDto> Details { get; init; } = [];
}

public sealed class AdminCompetitionStatusUpdateDetailDto
{
    public Guid CompetitionId { get; init; }

    public string PreviousStatusCode { get; init; } = string.Empty;

    public string? NewStatusCode { get; init; }

    public string? RuleCode { get; init; }

    public string? WarningCode { get; init; }

    public string? WarningMessage { get; init; }

    public bool Transitioned { get; init; }
}
