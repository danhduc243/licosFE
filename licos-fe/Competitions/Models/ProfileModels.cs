namespace licos_fe.Competitions.Models;

public class UserProfileDto
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public string? AvatarUrl { get; set; }
    public string? BackgroundUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public bool IsOnline { get; set; }
    public bool IsContactPublic { get; set; }
    public List<string> Roles { get; set; } = new();
}

public class UpdateProfileRequestDto
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? Contact { get; set; }
    public bool IsContactPublic { get; set; }
}

public class UploadBackgroundResponseDto
{
    public string BackgroundUrl { get; set; } = string.Empty;
}
