using System;

namespace licos_fe.Models
{
    public class PublicPostDto
    {
        public string Title { get; set; } = null!;
        public string? Excerpt { get; set; }
        public string Slug { get; set; } = null!;
        public DateTime? PublishedAt { get; set; }
        public UserDto CreatedByUser { get; set; } = null!;
    }

    public class UserDto
    {
        public string? FullName { get; set; }
        public string? AvatarUrl { get; set; }
    }
}
