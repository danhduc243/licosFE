using licos_fe.Competitions.Models;
using licos_fe.DTOs;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace licos_fe.Competitions.Services;

public sealed class ProfileApiClient : IProfileApiClient
{
    private readonly HttpClient _httpClient;

    public ProfileApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<UserProfileDto?> GetProfileAsync(
        string accessToken, Guid? id = null, CancellationToken cancellationToken = default)
    {
        var path = id.HasValue ? $"/api/user/profile?id={id.Value}" : "/api/user/profile";
        using var request = BuildRequest(HttpMethod.Get, path, accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<UserProfileDto>(cancellationToken);
    }

    public async Task<UserProfileDto?> UpdateProfileAsync(
        string accessToken, UpdateProfileRequestDto dto, CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Put, "/api/user/profile", accessToken, dto);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<UserProfileDto>(cancellationToken);
    }

    public async Task<string?> UploadBackgroundAsync(
        string accessToken, IFormFile file, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/user/profile/background");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        
        using var content = new MultipartFormDataContent();
        var fileStream = file.OpenReadStream();
        using var fileContent = new StreamContent(fileStream);
        if (!string.IsNullOrEmpty(file.ContentType))
        {
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
        }
        content.Add(fileContent, "file", file.FileName);
        
        request.Content = content;

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);
        
        var result = await response.Content.ReadFromJsonAsync<UploadBackgroundResponseDto>(cancellationToken);
        return result?.BackgroundUrl;
    }

    private static HttpRequestMessage BuildRequest(
        HttpMethod method, string path, string accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
            request.Content = JsonContent.Create(body);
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
