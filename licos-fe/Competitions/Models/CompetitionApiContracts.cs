using System.ComponentModel.DataAnnotations;

namespace licos_fe.Competitions.Models;

public sealed class CompetitionUpsertRequestDto
{
    public required string CompetitionCode { get; init; }

    public required string Title { get; init; }

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public required string SubmissionDriveUrl { get; init; }

    public Guid? BannerId { get; init; }

    public IReadOnlyCollection<Guid> OrganizerJudgeUserIds { get; init; } = [];

    public required string ParticipationModeCode { get; init; }

    public required string EvaluationModeCode { get; init; }

    public required string FundingSourceCode { get; init; }

    public decimal TotalBudgetVnd { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public int? MaxTeams { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime ExpectedResultsPublishedAt { get; init; }

    public int? AppealReceptionDays { get; init; }
}

public sealed class CompetitionConfigurationUpdateRequestDto
{
    public required CompetitionUpsertRequestDto Settings { get; init; }

    public IReadOnlyCollection<ScoringCriterionUpsertRequestDto> Criteria { get; init; } = [];

    public required string ExpectedVersionToken { get; init; }
}

public sealed class CompetitionWorkflowActionRequestDto
{
    public string? Note { get; init; }
}

public sealed class CompetitionForceCloseAppealsProceedRequestDto
{
    public string? Reason { get; init; }
}

public sealed class CompetitionForceCloseAppealsProceedResponseDto
{
    public Guid CompetitionId { get; init; }

    public string PreviousStatus { get; init; } = string.Empty;

    public string CurrentStatus { get; init; } = string.Empty;

    public int ForceClosedAppealCount { get; init; }

    public bool TransitionApplied { get; init; }

    public string? RuleCode { get; init; }

    public string? WarningCode { get; init; }

    public string? WarningMessage { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}

public sealed class CompetitionMentorRejectRequestDto
{
    [Required]
    public string? Reason { get; init; }
}

public sealed class ScoringCriteriaReplaceRequestDto
{
    public IReadOnlyCollection<ScoringCriterionUpsertRequestDto> Criteria { get; init; } = [];
}

public sealed class ScoringCriterionUpsertRequestDto
{
    public required string CriterionCode { get; init; }

    public required string CriterionName { get; init; }

    public string? Description { get; init; }

    public decimal MaxScore { get; init; }

    public decimal WeightPct { get; init; }

    public int? SortOrder { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed class ScoringCriterionResponseDto
{
    public Guid CriterionId { get; init; }

    public Guid CompetitionId { get; init; }

    public string CriterionCode { get; init; } = string.Empty;

    public string CriterionName { get; init; } = string.Empty;

    public string? Description { get; init; }

    public decimal MaxScore { get; init; }

    public decimal WeightPct { get; init; }

    public int SortOrder { get; init; }

    public bool IsActive { get; init; }

    public DateTime CreatedAt { get; init; }
}

public sealed class CompetitionResponseDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public string SubmissionDriveUrl { get; init; } = string.Empty;

    public Guid? BannerId { get; init; }

    public IReadOnlyCollection<Guid> OrganizerJudgeUserIds { get; init; } = [];

    public string StatusCode { get; init; } = string.Empty;

    public string? PreviousStatusCode { get; init; }

    public string ParticipationModeCode { get; init; } = string.Empty;

    public string EvaluationModeCode { get; init; } = string.Empty;

    public string FundingSourceCode { get; init; } = string.Empty;

    public decimal TotalBudgetVnd { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public int? MaxTeams { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime ExpectedResultsPublishedAt { get; init; }

    public int? AppealReceptionDays { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? ClosedAt { get; init; }

    public DateTime? ApprovedAt { get; init; }

    public Guid? ApprovedByUserId { get; init; }

    public string MentorReviewStatusCode { get; init; } = string.Empty;

    public DateTime? MentorReviewRequestedAt { get; init; }

    public Guid? MentorReviewRequestedByUserId { get; init; }

    public DateTime? MentorReviewedAt { get; init; }

    public Guid? MentorReviewedByUserId { get; init; }

    public string? MentorReviewNote { get; init; }

    public Guid CreatedByUserId { get; init; }

    public string? CreatedByDisplayName { get; init; }

    public string? CreatedByEmail { get; init; }

    public string? CreatedByAvatarUrl { get; init; }

    public Guid? UpdatedByUserId { get; init; }

    public DateTime? PausedAt { get; init; }

    public Guid? PausedByUserId { get; init; }

    public string? PauseReason { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }

    public string? VersionToken { get; init; }
}

public sealed class OrganizerJudgeCandidateDto
{
    public Guid UserId { get; init; }

    public string Email { get; init; } = string.Empty;

    public string? FullName { get; init; }

    public string? AvatarUrl { get; init; }
}

public sealed class OrganizerDashboardDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public OrganizerDashboardSummaryDto Summary { get; init; } = new();

    public IReadOnlyCollection<OrganizerDashboardCompetitionDto> Competitions { get; init; } = [];
}

public sealed class OrganizerDashboardSummaryDto
{
    public int TotalCompetitions { get; init; }

    public int ActiveParticipants { get; init; }

    public int PendingSubmissions { get; init; }

    public int UnreadMessages { get; init; }
}

public sealed class OrganizerDashboardCompetitionDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public string Group { get; init; } = "draft";

    public bool IsCreator { get; init; }

    public bool IsAssignedJudge { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public int ParticipantCount { get; init; }

    public int TeamCount { get; init; }

    public int SubmissionCount { get; init; }

    public int UnreadChatCount { get; init; }

    public int TimelineProgressPct { get; init; }
}

public sealed class MentorMonitorDetailDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public MentorMonitorCompetitionDto Competition { get; init; } = new();

    public MentorMonitorMetricsDto Metrics { get; init; } = new();

    public MentorMonitorControlsDto Controls { get; init; } = new();

    public IReadOnlyCollection<MentorMonitorActivityLogDto> ActivityLogs { get; init; } = [];
}

public sealed class MentorMonitorCompetitionDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public string? PreviousStatusCode { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? PausedAt { get; init; }

    public Guid? PausedByUserId { get; init; }

    public string? PauseReason { get; init; }
}

public sealed class MentorMonitorMetricsDto
{
    public string ActiveStageCode { get; init; } = "UNKNOWN";

    public int RegisteredCount { get; init; }

    public int SubmissionCount { get; init; }

    public int OpenAppealCount { get; init; }
}

public sealed class MentorMonitorControlsDto
{
    public bool CanSuspend { get; init; }

    public bool CanContinue { get; init; }
}

public sealed class MentorMonitorActivityLogDto
{
    public Guid AuditLogId { get; init; }

    public DateTime OccurredAtUtc { get; init; }

    public string ActionCode { get; init; } = string.Empty;

    public Guid? ActorUserId { get; init; }

    public string? ActorDisplayName { get; init; }

    public string? ActorEmail { get; init; }

    public string? DetailsJson { get; init; }
}

public sealed class MentorClosedCompetitionReportDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public MentorClosedCompetitionHeaderDto Competition { get; init; } = new();

    public decimal ApprovedBudgetVnd { get; init; }

    public decimal ActualUsedBudgetVnd { get; init; }

    public IReadOnlyCollection<MentorClosedCompetitionPrizeDto> Prizes { get; init; } = [];

    public IReadOnlyCollection<MentorClosedCompetitionAwardEvidenceDto> AwardEvidences { get; init; } = [];
}

public sealed class MentorClosedCompetitionHeaderDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string StatusCode { get; init; } = string.Empty;

    public DateTime? ClosedAt { get; init; }
}

public sealed class MentorClosedCompetitionPrizeDto
{
    public Guid PrizeId { get; init; }

    public string PrizeName { get; init; } = string.Empty;

    public string? PrizeDescription { get; init; }

    public int? RankFrom { get; init; }

    public int? RankTo { get; init; }

    public decimal? MonetaryValue { get; init; }

    public IReadOnlyCollection<MentorClosedCompetitionPrizeRewardDto> Rewards { get; init; } = [];
}

public sealed class MentorClosedCompetitionPrizeRewardDto
{
    public Guid PrizeRewardId { get; init; }

    public string RewardName { get; init; } = string.Empty;

    public string? Description { get; init; }

    public int Quantity { get; init; }

    public decimal Value { get; init; }

    public string? ImageUrl { get; init; }
}

public sealed class MentorClosedCompetitionAwardEvidenceDto
{
    public Guid PrizeAwardId { get; init; }

    public Guid PrizeId { get; init; }

    public string PrizeName { get; init; } = string.Empty;

    public Guid? UserId { get; init; }

    public string? UserName { get; init; }

    public Guid? TeamId { get; init; }

    public string? TeamName { get; init; }

    public DateTime AwardedAt { get; init; }

    public string? AwardNote { get; init; }

    public string? MediaUrl { get; init; }

    public bool IsAwarded { get; init; }

    public decimal CalculatedAwardValueVnd { get; init; }
}

public sealed class CompetitionConcurrencyConflictDto
{
    public string? Message { get; init; }

    public DateTime? CurrentUpdatedAt { get; init; }

    public string? CurrentVersionToken { get; init; }
}

public sealed class AuthCompetitionGroupedListDto
{
    public DateTime GeneratedAtUtc { get; init; }

    public IReadOnlyCollection<AuthCompetitionSummaryDto> Upcoming { get; init; } = [];

    public IReadOnlyCollection<AuthCompetitionSummaryDto> Ongoing { get; init; } = [];

    public IReadOnlyCollection<AuthCompetitionSummaryDto> Ended { get; init; } = [];
}

public sealed class AuthCompetitionSummaryDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string? Summary { get; init; }

    public string StatusCode { get; init; } = string.Empty;

    public string ParticipationModeCode { get; init; } = string.Empty;

    public string EvaluationModeCode { get; init; } = string.Empty;

    public string FundingSourceCode { get; init; } = string.Empty;

    public decimal TotalBudgetVnd { get; init; }

    public DateTime CreatedAt { get; init; }

    public bool IsCurrentUserParticipating { get; init; }

    public string MentorReviewStatusCode { get; init; } = string.Empty;

    public DateTime? MentorReviewRequestedAt { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? ClosedAt { get; init; }
}

public sealed class AuthCompetitionDetailDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string? Summary { get; init; }

    public string? Description { get; init; }

    public string? RulesText { get; init; }

    public string StatusCode { get; init; } = string.Empty;

    public string ParticipationModeCode { get; init; } = string.Empty;

    public string EvaluationModeCode { get; init; } = string.Empty;

    public string FundingSourceCode { get; init; } = string.Empty;

    public decimal TotalBudgetVnd { get; init; }

    public decimal OrganizerWeightPct { get; init; }

    public decimal LikeWeightPct { get; init; }

    public byte? MinTeamMembers { get; init; }

    public byte? MaxTeamMembers { get; init; }

    public int? MaxTeams { get; init; }
    public int? ApprovedCount { get; init; }
    public int? RegisteredCount { get; init; }

    public DateTime RegistrationOpenAt { get; init; }

    public DateTime RegistrationCloseAt { get; init; }

    public DateTime SubmissionOpenAt { get; init; }

    public DateTime SubmissionCloseAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public DateTime? ResultsPublishedAt { get; init; }

    public DateTime? AppealCloseAt { get; init; }

    public DateTime? ClosedAt { get; init; }

    public string MentorReviewStatusCode { get; init; } = string.Empty;

    public DateTime? MentorReviewRequestedAt { get; init; }

    public string? BannerUrl { get; init; }

    public bool IsResultsPublished { get; init; }

    public IReadOnlyCollection<CompetitionPrizeDto> Prizes { get; init; } = [];

    public IReadOnlyCollection<CompetitionMediaDto> Gallery { get; init; } = [];

    public IReadOnlyCollection<CompetitionResultItemDto> Results { get; init; } = [];

    public bool IsUserRegistered { get; init; }
    public string? UserRegistrationStatus { get; init; }
    public Guid? UserTeamId { get; init; }
    public string? UserTeamName { get; init; }
    public byte? UserTeamStatus { get; init; }
    public IReadOnlyCollection<UserPendingInviteDto> UserPendingInvites { get; init; } = [];
}

public sealed class UserPendingInviteDto
{
    public Guid InviteId { get; init; }
    public Guid TeamId { get; init; }
    public string TeamName { get; init; } = string.Empty;
    public DateTime InvitedAt { get; init; }
}

public sealed class CompetitionPrizeDto
{
    public Guid PrizeId { get; init; }

    public string PrizeCode { get; init; } = string.Empty;

    public string PrizeName { get; init; } = string.Empty;

    public string? PrizeDescription { get; init; }

    public string PrizeTargetTypeCode { get; init; } = string.Empty;

    public int? RankFrom { get; init; }

    public int? RankTo { get; init; }

    public int? Quantity { get; init; }

    public decimal? MonetaryValue { get; init; }
}

public sealed class CompetitionMediaDto
{
    public Guid MediaId { get; init; }

    public string Type { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;

    public string OriginalFileName { get; init; } = string.Empty;

    public DateTime? UploadedAt { get; init; }
}

public sealed class CompetitionResultItemDto
{
    public Guid SubmissionId { get; init; }

    public long? Rank { get; init; }

    public string? OwnerDisplayName { get; init; }

    public string OwnerTypeCode { get; init; } = string.Empty;

    public decimal? FinalScore { get; init; }

    public decimal? OrganizerNormalizedScore { get; init; }

    public long? LikeCount { get; init; }

    public DateTime? LatestSubmittedAt { get; init; }
}

public sealed class CompetitionCommentCreateRequestDto
{
    public string? Body { get; init; }
}

public sealed class CompetitionCommentDto
{
    public Guid CommentId { get; init; }

    public Guid CompetitionId { get; init; }

    public Guid UserId { get; init; }

    public string UserDisplayName { get; init; } = string.Empty;

    public string? UserAvatarUrl { get; init; }

    public string Body { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public DateTime? EditedAt { get; init; }

    public bool IsCurrentUserAuthor { get; init; }
}

public sealed class CompetitionVotingListDto
{
    public Guid CompetitionId { get; init; }

    public string CompetitionCode { get; init; } = string.Empty;

    public string CompetitionTitle { get; init; } = string.Empty;

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }

    public bool IsVotingOpenNow { get; init; }

    public IReadOnlyCollection<CompetitionVotingSubmissionDto> Submissions { get; init; } = [];
}

public sealed class CompetitionVotingSubmissionDto
{
    public Guid SubmissionId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string? Summary { get; init; }

    public string? DemoUrl { get; init; }

    public string? DemoThumbnailUrl { get; init; }

    public string OwnerTypeCode { get; init; } = string.Empty;

    public string? OwnerDisplayName { get; init; }

    public string? OwnerAvatarUrl { get; init; }

    public DateTime? LatestSubmittedAt { get; init; }

    public long LikeCount { get; init; }

    public bool IsLikedByCurrentUser { get; init; }
}

public sealed class VoteSubmissionRequestApiDto
{
    public string Action { get; init; } = "TOGGLE";
}

public sealed class VoteSubmissionResponseDto
{
    public Guid CompetitionId { get; init; }

    public Guid SubmissionId { get; init; }

    public bool IsLiked { get; init; }

    public long LikeCount { get; init; }

    public string ActionResult { get; init; } = string.Empty;

    public DateTime ProcessedAt { get; init; }

    public DateTime? VotingOpenAt { get; init; }

    public DateTime? VotingCloseAt { get; init; }
}

public sealed class CompetitionParticipantSummaryDto
{
    public Guid ParticipantId { get; init; }

    public Guid CompetitionId { get; init; }

    public Guid UserId { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public string? Email { get; init; }

    public string? AvatarUrl { get; init; }

    public string RegistrationStatusCode { get; init; } = string.Empty;

    public DateTime RegisteredAt { get; init; }

    public DateTime? WithdrawnAt { get; init; }

    public DateTime? DisqualifiedAt { get; init; }

    public string? Notes { get; init; }

    public Guid? TeamId { get; init; }

    public string? TeamName { get; init; }

    public byte? TeamStatusCode { get; init; }

    public bool IsActiveTeamMember { get; init; }

    public bool IsTeamLeader { get; init; }
}

public sealed class CompetitionParticipantRemoveRequestDto
{
    [Required]
    public string? RemovalTypeCode { get; init; }

    [Required]
    public string? Reason { get; init; }

    public Guid? ReplacementCaptainUserId { get; init; }
}

public sealed class CompetitionParticipantRemoveResponseDto
{
    public required CompetitionParticipantSummaryDto Participant { get; init; }

    public string PreviousParticipantStatusCode { get; init; } = string.Empty;

    public string NewParticipantStatusCode { get; init; } = string.Empty;

    public bool TeamMemberDeactivated { get; init; }

    public bool CaptainReassigned { get; init; }

    public Guid? TeamId { get; init; }

    public string? TeamName { get; init; }
}

public sealed class CompetitionTeamActionRequestDto
{
    [Required]
    public string? Reason { get; init; }
}

public sealed class CompetitionTeamActionResponseDto
{
    public Guid CompetitionId { get; init; }

    public Guid TeamId { get; init; }

    public string ActionCode { get; init; } = string.Empty;

    public int AffectedParticipantCount { get; init; }

    public string ParticipantStatusApplied { get; init; } = string.Empty;

    public byte TeamStatusCode { get; init; }

    public string? TeamSubmissionStatusCode { get; init; }

    public DateTime OccurredAtUtc { get; init; }
}
