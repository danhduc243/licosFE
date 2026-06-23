using System.Net.Http.Headers;
using System.Net.Http.Json;
using licos_fe.Competitions.Models;
using Microsoft.AspNetCore.WebUtilities;

namespace licos_fe.Competitions.Services;

public sealed class AppealApiClient(HttpClient httpClient) : IAppealApiClient
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<List<AppealCaseResponseVm>> GetMyAppealsAsync(
        Guid competitionId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["competitionId"] = competitionId.ToString()
        };

        var path = QueryHelpers.AddQueryString("/api/AppealCase/my", query);
        using var request = BuildRequest(HttpMethod.Get, path, accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<List<AppealCaseResponseVm>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<AppealCaseResponseVm> CreateAppealAsync(
        CreateAppealCaseRequest requestDto,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Post, "/api/AppealCase", accessToken, requestDto);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<AppealCaseResponseVm>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    // ───────── Organizer ─────────

    public async Task<List<AppealCaseResponseVm>> GetAllAppealsForOrganizerAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/AppealCase/organizer/all", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<List<AppealCaseResponseVm>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<List<AppealCaseResponseVm>> GetAppealsByCompetitionAsync(
        Guid competitionId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        var path = $"/api/AppealCase/competition/{competitionId}";
        using var request = BuildRequest(HttpMethod.Get, path, accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<List<AppealCaseResponseVm>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<AppealCaseResponseVm> ResolveAppealAsync(
        Guid appealCaseId,
        ResolveAppealCaseRequest resolveRequest,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        var path = $"/api/AppealCase/{appealCaseId}/resolve";
        using var request = BuildRequest(HttpMethod.Post, path, accessToken, resolveRequest);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content
            .ReadFromJsonAsync<AppealCaseResponseVm>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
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

        var message = $"Backend API returned {(int)response.StatusCode} {response.ReasonPhrase}.";

        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                var json = System.Text.Json.JsonDocument.Parse(content);
                if (json.RootElement.TryGetProperty("message", out var msgProp))
                {
                    message = msgProp.GetString() ?? message;
                }
                else
                {
                    message = content;
                }
            }
            catch
            {
                message = content;
            }
        }

        throw new BackendApiException(response.StatusCode, message);
    }
}
