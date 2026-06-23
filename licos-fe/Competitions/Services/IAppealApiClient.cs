using licos_fe.Competitions.Models;

namespace licos_fe.Competitions.Services;

public interface IAppealApiClient
{
    Task<List<AppealCaseResponseVm>> GetMyAppealsAsync(
        Guid competitionId,
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<AppealCaseResponseVm> CreateAppealAsync(
        CreateAppealCaseRequest request,
        string accessToken,
        CancellationToken cancellationToken = default);

    // ───────── Organizer ─────────

    Task<List<AppealCaseResponseVm>> GetAllAppealsForOrganizerAsync(
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<List<AppealCaseResponseVm>> GetAppealsByCompetitionAsync(
        Guid competitionId,
        string accessToken,
        CancellationToken cancellationToken = default);

    Task<AppealCaseResponseVm> ResolveAppealAsync(
        Guid appealCaseId,
        ResolveAppealCaseRequest request,
        string accessToken,
        CancellationToken cancellationToken = default);
}
