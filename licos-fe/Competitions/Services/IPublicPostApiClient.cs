using licos_fe.Competitions.Models;

namespace licos_fe.Competitions.Services;

public interface IPublicPostApiClient
{
    Task<List<PublicPostResponseVm>> GetMyPostsAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<PublicPostResponseVm> CreatePostAsync(
        string title,
        string contentHtml,
        string statusCode,
        string? excerpt,
        Stream? coverImageStream,
        string? coverImageFileName,
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<PublicPostResponseVm> UpdatePostAsync(
        Guid postId,
        string title,
        string contentHtml,
        string statusCode,
        string? excerpt,
        Stream? coverImageStream,
        string? coverImageFileName,
        string accessToken,
        CancellationToken cancellationToken = default);

    Task DeletePostAsync(
        Guid postId,
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<List<PublicPostResponseVm>> GetPublishedPostsAsync(
        CancellationToken cancellationToken = default);

    Task<PublicPostResponseVm> GetPostByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
