using System.ComponentModel.DataAnnotations;

namespace licos_fe.Competitions.Models;

// ───────── Request ─────────

public class CreateAppealCaseRequest
{
    [Required]
    public Guid CompetitionId { get; set; }

    [Required]
    [MaxLength(2000)]
    public string AppealReason { get; set; } = null!;

    [MaxLength(200)]
    public string? TargetScoreComponent { get; set; }
}

// ───────── Response View-Models ─────────

public class AppealCaseResponseVm
{
    public Guid AppealCaseId { get; set; }
    public Guid CompetitionId { get; set; }
    public string? CompetitionTitle { get; set; }
    public Guid SubmissionId { get; set; }
    public string StatusCode { get; set; } = null!;
    public string AppealReason { get; set; } = null!;
    public string? ResolutionSummary { get; set; }
    public string? TargetScoreComponent { get; set; }

    public decimal? OfficialScoreValue { get; set; }
    public int? RankNumber { get; set; }

    public decimal OldFinalScore { get; set; }
    public int? OldRankNumber { get; set; }

    public Guid ConversationId { get; set; }

    public string? RequesterUserName { get; set; }
    public string? RequesterEmail { get; set; }

    public DateTime SubmittedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string RowVersion { get; set; } = null!;

    public decimal? FinalResolvedScore { get; set; }
    public int TotalJudgesRequired { get; set; }
    public int TotalJudgesResponded { get; set; }
    public bool CurrentUserHasResolved { get; set; }
    public string? CurrentUserEventTypeCode { get; set; }

    public List<AppealEventResponseVm> Events { get; set; } = new();
}

public class AppealEventResponseVm
{
    public Guid AppealEventId { get; set; }
    public string EventTypeCode { get; set; } = null!;
    public DateTime EventAt { get; set; }
    public string? EventNote { get; set; }
    public Guid? EventByUserId { get; set; }
    public string? EventByUserName { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
}

// ───────── Organizer Request ─────────

public class ResolveAppealCaseRequest
{
    [MaxLength(2000)]
    public string? ResolutionSummary { get; set; }

    [Required]
    [MaxLength(50)]
    public string ActionTaken { get; set; } = null!;

    public string? RowVersion { get; set; }

    /// <summary>
    /// The FinalScore captured BEFORE the Grade page updates it.
    /// </summary>
    public decimal? OriginalFinalScore { get; set; }
}
