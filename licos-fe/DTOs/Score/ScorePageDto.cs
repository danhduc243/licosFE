namespace licos_fe.DTOs.Score
{
    public class ScorePageDto
    {
        public ScoreSubmissionDetailDto scoreSubmissionDetail { get; set; } = null!;
        public List<CriterionScoreDto> Scores { get; set; } = new();
        public string EvaluationMode { get; set; } = "";
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }
}
