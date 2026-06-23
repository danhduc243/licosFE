namespace licos_fe.Competitions.Models;

// ───────── Response View-Model ─────────

public class PublicPostResponseVm
{
    public Guid PublicPostId { get; set; }
    public string PostCode { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Excerpt { get; set; }
    public string ContentHtml { get; set; } = null!;
    public string StatusCode { get; set; } = null!;
    public string? CoverMediaUrl { get; set; }
    public Guid? CoverMediaId { get; set; }
    public DateTime? PublishedAt { get; set; }
    public string? CreatedByUserName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public AuthorProfileVm? Author { get; set; }
}

public class AuthorCompetitionVm
{
    public string CompetitionCode { get; set; } = null!;
    public string Title { get; set; } = null!;
}

public class AuthorProfileVm
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = null!;
    public string? AvatarUrl { get; set; }
    public string? Role { get; set; }
    public List<AuthorCompetitionVm> OrganizedCompetitions { get; set; } = new();
}
