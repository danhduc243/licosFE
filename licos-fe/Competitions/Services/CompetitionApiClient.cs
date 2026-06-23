using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using licos_fe.Competitions.Models;
using Microsoft.AspNetCore.WebUtilities;

namespace licos_fe.Competitions.Services;

public sealed class CompetitionApiClient(HttpClient httpClient) : ICompetitionApiClient
{
    private readonly HttpClient _httpClient = httpClient;

    public async Task<IReadOnlyCollection<CompetitionResponseDto>> ListAsync(
        string accessToken,
        string? status,
        bool mine,
        CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["status"] = string.IsNullOrWhiteSpace(status) ? null : status,
            ["mine"] = mine ? "true" : "false"
        };

        var path = QueryHelpers.AddQueryString("/api/competitions", query);
        using var request = BuildRequest(HttpMethod.Get, path, accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<CompetitionResponseDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<CompetitionResponseDto?> GetByIdAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/competitions/{competitionId}", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload;
    }

    public async Task<CompetitionResponseDto> CreateDraftAsync(
        string accessToken,
        CompetitionUpsertRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, "/api/competitions", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionResponseDto> UpdateCompetitionSettingsAsync(
        string accessToken,
        Guid competitionId,
        CompetitionUpsertRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Put, $"/api/competitions/{competitionId}", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionResponseDto> UpdateCompetitionConfigurationAsync(
        string accessToken,
        Guid competitionId,
        CompetitionConfigurationUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Put, $"/api/competitions/{competitionId}/configuration", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var content = response.Content is null
                ? null
                : await response.Content.ReadAsStringAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(content))
            {
                CompetitionConcurrencyConflictDto? conflictPayload = null;
                try
                {
                    conflictPayload = JsonSerializer.Deserialize<CompetitionConcurrencyConflictDto>(
                        content,
                        new JsonSerializerOptions(JsonSerializerDefaults.Web));
                }
                catch (JsonException)
                {
                    // fall back to generic backend error below
                }

                if (conflictPayload is not null
                    && (!string.IsNullOrWhiteSpace(conflictPayload.CurrentVersionToken) || conflictPayload.CurrentUpdatedAt.HasValue))
                {
                    throw new CompetitionConcurrencyConflictException(
                        message: conflictPayload.Message ?? "Competition was updated by another user.",
                        currentVersionToken: conflictPayload.CurrentVersionToken,
                        currentUpdatedAt: conflictPayload.CurrentUpdatedAt);
                }

                throw new BackendApiException(response.StatusCode, content);
            }

            throw new BackendApiException(response.StatusCode, "Backend API returned 409 Conflict.");
        }

        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task DeleteOrCancelAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Delete, $"/api/competitions/{competitionId}", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);
    }

    public async Task<CompetitionResponseDto> SubmitMentorReviewAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, $"/api/competitions/{competitionId}/submit-mentor-review", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionResponseDto> MentorApproveAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, $"/api/competitions/{competitionId}/mentor-approve", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionResponseDto> MentorRejectAsync(
        string accessToken,
        Guid competitionId,
        CompetitionMentorRejectRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, $"/api/competitions/{competitionId}/mentor-reject", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<IReadOnlyCollection<CompetitionResponseDto>> GetMentorReviewQueueAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/competitions/mentor-review-queue", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<CompetitionResponseDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<IReadOnlyCollection<CompetitionResponseDto>> GetMentorMonitorQueueAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/competitions/mentor-monitor", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<CompetitionResponseDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<MentorMonitorDetailDto> GetMentorMonitorDetailAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/competitions/{competitionId}/mentor-monitor", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<MentorMonitorDetailDto>(cancellationToken);
        return payload ?? new MentorMonitorDetailDto();
    }

    public async Task<MentorClosedCompetitionReportDto> GetMentorClosedReportAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/competitions/{competitionId}/mentor-closed-report", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<MentorClosedCompetitionReportDto>(cancellationToken);
        return payload ?? new MentorClosedCompetitionReportDto();
    }

    public async Task<OrganizerDashboardDto> GetOrganizerDashboardAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/competitions/organizer/dashboard", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<OrganizerDashboardDto>(cancellationToken);
        return payload ?? new OrganizerDashboardDto();
    }

    public async Task<CompetitionResponseDto> MentorSuspendAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, $"/api/competitions/{competitionId}/mentor-suspend", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionResponseDto> MentorContinueAsync(
        string accessToken,
        Guid competitionId,
        CompetitionWorkflowActionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, $"/api/competitions/{competitionId}/mentor-continue", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionForceCloseAppealsProceedResponseDto> ForceCloseAppealsAndProceedAsync(
        string accessToken,
        Guid competitionId,
        CompetitionForceCloseAppealsProceedRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(
            HttpMethod.Post,
            $"/api/competitions/{competitionId}/force-close-appeals-proceed",
            accessToken,
            request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionForceCloseAppealsProceedResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<IReadOnlyCollection<CompetitionParticipantSummaryDto>> GetParticipantsAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/competitions/{competitionId}/participants", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<CompetitionParticipantSummaryDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<IReadOnlyCollection<OrganizerJudgeCandidateDto>> GetOrganizerJudgeCandidatesAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, "/api/competitions/organizer-judge-candidates", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<OrganizerJudgeCandidateDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<CompetitionParticipantRemoveResponseDto> RemoveParticipantAsync(
        string accessToken,
        Guid competitionId,
        Guid participantId,
        CompetitionParticipantRemoveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(
            HttpMethod.Post,
            $"/api/competitions/{competitionId}/participants/{participantId}/remove",
            accessToken,
            request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionParticipantRemoveResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionTeamActionResponseDto> SuspendTeamAsync(
        string accessToken,
        Guid competitionId,
        Guid teamId,
        CompetitionTeamActionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(
            HttpMethod.Post,
            $"/api/competitions/{competitionId}/teams/{teamId}/suspend",
            accessToken,
            request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionTeamActionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<CompetitionTeamActionResponseDto> RemoveTeamAsync(
        string accessToken,
        Guid competitionId,
        Guid teamId,
        CompetitionTeamActionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(
            HttpMethod.Post,
            $"/api/competitions/{competitionId}/teams/{teamId}/remove",
            accessToken,
            request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionTeamActionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty response.");
    }

    public async Task<IReadOnlyCollection<ScoringCriterionResponseDto>> GetScoringCriteriaAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/competitions/{competitionId}/scoring-criteria", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<ScoringCriterionResponseDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<IReadOnlyCollection<ScoringCriterionResponseDto>> ReplaceScoringCriteriaAsync(
        string accessToken,
        Guid competitionId,
        ScoringCriteriaReplaceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Put, $"/api/competitions/{competitionId}/scoring-criteria", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<ScoringCriterionResponseDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<AuthCompetitionGroupedListDto> GetAuthCompetitionListAsync(
        string accessToken,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["status"] = string.IsNullOrWhiteSpace(status) ? null : status
        };

        var path = QueryHelpers.AddQueryString("/api/competitions/auth/list", query);
        using var request = BuildRequest(HttpMethod.Get, path, accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<AuthCompetitionGroupedListDto>(cancellationToken);
        return payload ?? new AuthCompetitionGroupedListDto();
    }

    public async Task<AuthCompetitionDetailDto?> GetAuthCompetitionDetailAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/competitions/{competitionId}/auth/detail", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        var payload = await response.Content.ReadFromJsonAsync<AuthCompetitionDetailDto>(cancellationToken);
        return payload;
    }

    public async Task<IReadOnlyCollection<CompetitionCommentDto>> GetCompetitionCommentsAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/competitions/{competitionId}/comments", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<CompetitionCommentDto>>(cancellationToken);
        return payload ?? [];
    }

    public async Task<CompetitionCommentDto> CreateCompetitionCommentAsync(
        string accessToken,
        Guid competitionId,
        CompetitionCommentCreateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, $"/api/competitions/{competitionId}/comments", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionCommentDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty comment response.");
    }

    public async Task<IReadOnlyCollection<PrizeDto>> GetPrizesByCompetitionIdAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/Prize/competition/{competitionId}", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<BaseResponse<IEnumerable<PrizeDto>>>(cancellationToken);
        return payload?.Data?.ToList() ?? [];
    }
    public async Task<CompetitionVotingListDto> GetCompetitionVotingSubmissionsAsync(
        string accessToken,
        Guid competitionId,
        CancellationToken cancellationToken = default)
    {
        using var request = BuildRequest(HttpMethod.Get, $"/api/submission/competition/{competitionId}/voting-submissions", accessToken);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<CompetitionVotingListDto>(cancellationToken);
        return payload ?? new CompetitionVotingListDto();
    }

    public async Task<VoteSubmissionResponseDto> VoteSubmissionAsync(
        string accessToken,
        Guid submissionId,
        VoteSubmissionRequestApiDto request,
        CancellationToken cancellationToken = default)
    {
        using var httpRequest = BuildRequest(HttpMethod.Post, $"/api/submission/{submissionId}/vote", accessToken, request);
        using var response = await _httpClient.SendAsync(httpRequest, cancellationToken);
        await EnsureSuccessAsync(response);

        var payload = await response.Content.ReadFromJsonAsync<VoteSubmissionResponseDto>(cancellationToken);
        return payload ?? throw new InvalidOperationException("Backend returned an empty vote response.");
    }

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
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var content = response.Content is null
            ? null
            : await response.Content.ReadAsStringAsync();

        var message = string.IsNullOrWhiteSpace(content)
            ? $"Backend API returned {(int)response.StatusCode} {response.ReasonPhrase}."
            : content;

        throw new BackendApiException(response.StatusCode, message);
    }
}

public sealed class BackendApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public sealed class CompetitionConcurrencyConflictException(
    string message,
    string? currentVersionToken,
    DateTime? currentUpdatedAt) : Exception(message)
{
    public string? CurrentVersionToken { get; } = currentVersionToken;

    public DateTime? CurrentUpdatedAt { get; } = currentUpdatedAt;
}
