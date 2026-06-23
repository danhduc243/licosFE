using licos_fe.Competitions.Models;

namespace licos_fe.Competitions.Services;

public interface ICompetitionApiClient
{
    Task<IReadOnlyCollection<CompetitionResponseDto>> ListAsync(
        string accessToken,
        string? status,
        bool mine,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto?> GetByIdAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> CreateDraftAsync(
        string accessToken,
        CompetitionUpsertRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> UpdateCompetitionSettingsAsync(
        string accessToken,
        Guid competitionId,
        CompetitionUpsertRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> UpdateCompetitionConfigurationAsync(
        string accessToken,
        Guid competitionId,
        CompetitionConfigurationUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    Task DeleteOrCancelAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> SubmitMentorReviewAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> MentorApproveAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> MentorRejectAsync(
        string accessToken,
        Guid competitionId,
        CompetitionMentorRejectRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CompetitionResponseDto>> GetMentorReviewQueueAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CompetitionResponseDto>> GetMentorMonitorQueueAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<MentorMonitorDetailDto> GetMentorMonitorDetailAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<MentorClosedCompetitionReportDto> GetMentorClosedReportAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<OrganizerDashboardDto> GetOrganizerDashboardAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> MentorSuspendAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionResponseDto> MentorContinueAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionForceCloseAppealsProceedResponseDto> ForceCloseAppealsAndProceedAsync(
        string accessToken,
        Guid competitionId,
        CompetitionForceCloseAppealsProceedRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CompetitionParticipantSummaryDto>> GetParticipantsAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<OrganizerJudgeCandidateDto>> GetOrganizerJudgeCandidatesAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<CompetitionParticipantRemoveResponseDto> RemoveParticipantAsync(
        string accessToken,
        Guid competitionId,
        Guid participantId,
        CompetitionParticipantRemoveRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionTeamActionResponseDto> SuspendTeamAsync(
        string accessToken,
        Guid competitionId,
        Guid teamId,
        CompetitionTeamActionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CompetitionTeamActionResponseDto> RemoveTeamAsync(
        string accessToken,
        Guid competitionId,
        Guid teamId,
        CompetitionTeamActionRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ScoringCriterionResponseDto>> GetScoringCriteriaAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ScoringCriterionResponseDto>> ReplaceScoringCriteriaAsync(
        string accessToken,
        Guid competitionId,
        ScoringCriteriaReplaceRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AuthCompetitionGroupedListDto> GetAuthCompetitionListAsync(
        string accessToken,
        string? status,
        CancellationToken cancellationToken = default);

    Task<AuthCompetitionDetailDto?> GetAuthCompetitionDetailAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CompetitionCommentDto>> GetCompetitionCommentsAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<CompetitionCommentDto> CreateCompetitionCommentAsync(
        string accessToken,
        Guid competitionId,
        CompetitionCommentCreateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<PrizeDto>> GetPrizesByCompetitionIdAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);
    Task<CompetitionVotingListDto> GetCompetitionVotingSubmissionsAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default);

    Task<VoteSubmissionResponseDto> VoteSubmissionAsync(
        string accessToken,
        Guid submissionId,
        VoteSubmissionRequestApiDto request,
        CancellationToken cancellationToken = default);
}
