using System;
using System.Collections.Generic;

namespace licos_fe.Models
{
    public class TeamDto
    {
        public Guid TeamId { get; set; }
        public Guid CompetitionId { get; set; }
        public string? TeamName { get; set; }
        public string? Description { get; set; }
        public byte Status { get; set; }
        public bool HasPendingInvite { get; set; }
        public int? MaxTeamSize { get; set; }
        public DateTime? RegistrationDeadline { get; set; }
        public List<TeamMemberDto> Members { get; set; } = new();
        public List<TeamPendingInviteDto> PendingInvites { get; set; } = new();
    }

    public class TeamPendingInviteDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string? Email { get; set; }
        public string? AvatarUrl { get; set; }
    }

    public class TeamMemberDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string? Email { get; set; }
        public string? AvatarUrl { get; set; }
        public bool IsLeader { get; set; }
        public bool IsDisqualified { get; set; }
    public bool IsWithdrawn { get; set; }

        public DateTime? JoinedAt { get; set; }
    }

    public class TeamInviteDto
    {
        public Guid InviteId { get; set; }
        public Guid TeamId { get; set; }
        public string TeamName { get; set; } = null!;
        public Guid CompetitionId { get; set; }
        public string CompetitionTitle { get; set; } = null!;
        public byte State { get; set; }
        public DateTime InvitedAt { get; set; }
    }

    public class UserSearchDto
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string? Email { get; set; }
        public string? AvatarUrl { get; set; }
        public string Status { get; set; } = null!; // Available, Invited, Joined, Declined
    }
}
