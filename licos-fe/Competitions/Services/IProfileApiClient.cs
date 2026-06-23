using licos_fe.Competitions.Models;
using licos_fe.DTOs;

namespace licos_fe.Competitions.Services;

public interface IProfileApiClient
{
    Task<UserProfileDto?> GetProfileAsync(string accessToken, Guid? id = null, CancellationToken cancellationToken = default);
    Task<UserProfileDto?> UpdateProfileAsync(string accessToken, UpdateProfileRequestDto dto, CancellationToken cancellationToken = default);
    Task<string?> UploadBackgroundAsync(string accessToken, IFormFile file, CancellationToken cancellationToken = default);
}
