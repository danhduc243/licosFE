using System.Net.Http.Headers;
using System.Net.Http.Json;
using licos_fe.Competitions.Models;

namespace licos_fe.Competitions.Services;

public sealed class PublicPostApiClient(HttpClient httpClient) : IPublicPostApiClient
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<List<PublicPostResponseVm>> GetMyPostsAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/PublicPost/my", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<List<PublicPostResponseVm>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<PublicPostResponseVm> CreatePostAsync(
        string title,
        string contentHtml,
        string statusCode,
        string? excerpt,
        Stream? coverImageStream,
        string? coverImageFileName,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(title), "Title");
        form.Add(new StringContent(contentHtml), "ContentHtml");
        form.Add(new StringContent(statusCode), "StatusCode");

        if (!string.IsNullOrWhiteSpace(excerpt))
            form.Add(new StringContent(excerpt), "Excerpt");

        if (coverImageStream != null && !string.IsNullOrWhiteSpace(coverImageFileName))
        {
            var streamContent = new StreamContent(coverImageStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(streamContent, "CoverImage", coverImageFileName);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/PublicPost");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = form;

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<PublicPostResponseVm>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<PublicPostResponseVm> UpdatePostAsync(
        Guid postId,
        string title,
        string contentHtml,
        string statusCode,
        string? excerpt,
        Stream? coverImageStream,
        string? coverImageFileName,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(title), "Title");
        form.Add(new StringContent(contentHtml), "ContentHtml");
        form.Add(new StringContent(statusCode), "StatusCode");

        if (!string.IsNullOrWhiteSpace(excerpt))
            form.Add(new StringContent(excerpt), "Excerpt");

        if (coverImageStream != null && !string.IsNullOrWhiteSpace(coverImageFileName))
        {
            var streamContent = new StreamContent(coverImageStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(streamContent, "CoverImage", coverImageFileName);
        }

        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/PublicPost/{postId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = form;

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<PublicPostResponseVm>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task DeletePostAsync(
        Guid postId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Delete, $"/api/PublicPost/{postId}", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);
    }

    public async Task<List<PublicPostResponseVm>> GetPublishedPostsAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/PublicPost/published");
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<List<PublicPostResponseVm>>(cancellationToken);
        return payload ?? new List<PublicPostResponseVm>();
    }

    public async Task<PublicPostResponseVm> GetPostByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/PublicPost/{id}");
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<PublicPostResponseVm>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Failed to deserialize response.");
    }

    // ───────── Helpers ─────────

    private static HttpRequestMessage BuildRequest(
        HttpMethod method,
        string path,
        string accessToken,
        object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return request;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;

        var content = response.Content is null
            ? null
            : await response.Content.ReadAsStringAsync();

        var message = string.IsNullOrWhiteSpace(content)
            ? $"Backend API returned {(int)response.StatusCode} {response.ReasonPhrase}."
            : content;

        throw new BackendApiException(response.StatusCode, message);
    }
}
