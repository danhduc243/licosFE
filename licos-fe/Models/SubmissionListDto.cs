namespace licos_fe.Models
{
    public class SubmissionListDto
    {
        public Guid SubmissionId { get; set; }

        public string OwnerName { get; set; } = default!;

        public string? LatestVersion { get; set; }

        public DateTime? LatestSubmittedAt { get; set; }

        public string StatusCode { get; set; } = default!;

        public decimal? CurrentScore { get; set; }

        public string ParticipationMode { get; set; } = null!;
    }
}
