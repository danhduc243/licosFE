namespace licos_fe.DTOs.FinalizeCompetition
{
    public class FinalizeReportDto
    {
        public CompetitionSummaryDto Competition { get; set; } = new();
        public ParticipationSummaryDto Participation { get; set; } = new();
        public SubmissionSummaryDto Submission { get; set; } = new();
        public ScoringSummaryDto Scoring { get; set; } = new();
        public VotingSummaryDto Voting { get; set; } = new();
        public ResultSummaryDto Result { get; set; } = new();
        public FinalizationStatusDto Finalization { get; set; } = new();
        public FinalizeTimelineDto Timeline { get; set; } = new();
        public TimelineStatusDto TimelineStatus { get; set; } = new();

    }
}
