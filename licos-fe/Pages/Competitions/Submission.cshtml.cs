using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Competitions;

public class SubmissionModel : PageModel
{
    private readonly IHttpClientFactory _http;
    private readonly string _apiBaseUrl;

    public SubmissionModel(IHttpClientFactory http, IConfiguration configuration)
    {
        _http = http;
        _apiBaseUrl = (configuration["Api:BaseUrl"] ?? "https://localhost:7097").TrimEnd('/');
    }

    [BindProperty(SupportsGet = true)]
    public Guid CompetitionId { get; set; }

    [BindProperty]
    public SubmissionInputVm Input { get; set; } = new();

    public SubmissionResponseVm? ExistingSubmission { get; set; }
    public string CompetitionTitle { get; set; } = "Nộp hồ sơ dự thi";

    public DateTime? SubmissionOpenUtc { get; set; }
    public DateTime? SubmissionDeadlineUtc { get; set; }
    public string? SubmissionDriveUrl { get; set; }

    public bool IsTeamCompetition { get; set; }
    public bool IsTeamLeader { get; set; }
    public string? ParticipantStatus { get; set; }

    public bool IsParticipantWithdrawn =>
        string.Equals(ParticipantStatus, "WITHDRAWN", StringComparison.OrdinalIgnoreCase);

    public bool IsParticipantDisqualified =>
        string.Equals(ParticipantStatus, "DISQUALIFIED", StringComparison.OrdinalIgnoreCase);

    public bool IsParticipantBlocked => IsParticipantWithdrawn || IsParticipantDisqualified;

    public bool CanSubmit => !IsParticipantBlocked && (!IsTeamCompetition || IsTeamLeader);

    public string? Message { get; set; }
    public string? Error { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid competitionId)
    {
        CompetitionId = competitionId;
        Input.CompetitionId = competitionId;

        await LoadCompetitionContextAsync();
        await LoadTeamRoleAsync();
        await LoadExistingSubmissionAsync();

        if (ExistingSubmission?.LatestVersion != null)
        {
            Input.Title = ExistingSubmission.LatestVersion.Title;
            Input.Summary = ExistingSubmission.LatestVersion.Summary;
            Input.SourceCodeUrl = ExistingSubmission.LatestVersion.SourceCodeUrl;
            Input.DemoUrl = ExistingSubmission.LatestVersion.DemoUrl;
            Input.ReleaseNotes = ExistingSubmission.LatestVersion.ReleaseNotes;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid competitionId)
    {
        CompetitionId = competitionId;
        Input.CompetitionId = competitionId;

        await LoadCompetitionContextAsync();
        await LoadTeamRoleAsync();

        if (IsParticipantBlocked)
        {
            Error = IsParticipantWithdrawn
                ? (IsTeamCompetition ? "Bạn đã rút khỏi cuộc thi. Không thể nộp bài cho đội." : "Bạn đã rút khỏi cuộc thi. Không thể nộp bài.")
                : (IsTeamCompetition ? "Bạn đã bị tước quyền tham gia. Không thể nộp bài cho đội." : "Bạn đã bị tước quyền tham gia. Không thể nộp bài.");
            await LoadExistingSubmissionAsync();
            return Page();
        }

        if (!CanSubmit)
        {
            Error = "Chỉ trưởng nhóm mới có thể nộp bài cho nhóm.";
            await LoadExistingSubmissionAsync();
            return Page();
        }

        if (!ModelState.IsValid)
        {
            await LoadExistingSubmissionAsync();
            return Page();
        }

        bool isDriveSubmission = !string.IsNullOrWhiteSpace(SubmissionDriveUrl);
        if (isDriveSubmission)
        {
            if (string.IsNullOrWhiteSpace(Input.SourceCodeUrl) || !Input.SourceCodeUrl.Contains("drive.google.com", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("Input.SourceCodeUrl", "Bạn phải dán đường liên kết đến file bạn đã tải lên thư mục Google Drive (link phải bắt buộc chứa 'drive.google.com').");
                await LoadExistingSubmissionAsync();
                return Page();
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(Input.SourceCodeUrl) && string.IsNullOrWhiteSpace(Input.DemoUrl))
            {
                ModelState.AddModelError(string.Empty, "Bạn phải cung cấp ít nhất một đường dẫn (Source Code hoặc Demo) vì cuộc thi này không bắt buộc nộp qua thư mục Drive.");
                await LoadExistingSubmissionAsync();
                return Page();
            }
        }

        await LoadExistingSubmissionAsync();

        var client = CreateAuthedBeClient();
        HttpResponseMessage res;

        if (ExistingSubmission == null)
        {
            var createDto = new
            {
                competitionId = Input.CompetitionId,
                title = Input.Title.Trim(),
                summary = NormalizeEmptyToNull(Input.Summary),
                sourceCodeUrl = NormalizeEmptyToNull(Input.SourceCodeUrl),
                demoUrl = NormalizeEmptyToNull(Input.DemoUrl)
            };

            res = await client.PostAsJsonAsync(
                BuildBeUrl("/api/submission"),
                createDto);
        }
        else
        {
            var updateDto = new
            {
                title = Input.Title.Trim(),
                summary = NormalizeEmptyToNull(Input.Summary),
                sourceCodeUrl = NormalizeEmptyToNull(Input.SourceCodeUrl),
                demoUrl = NormalizeEmptyToNull(Input.DemoUrl),
                releaseNotes = NormalizeEmptyToNull(Input.ReleaseNotes)
            };

            res = await client.PutAsJsonAsync(
                BuildBeUrl($"/api/submission/{ExistingSubmission.SubmissionId}"),
                updateDto);
        }

        if (!res.IsSuccessStatusCode)
        {
            Error = await ExtractErrorMessageAsync(res);
            await LoadCompetitionContextAsync();
            await LoadExistingSubmissionAsync();
            return Page();
        }

        Message = ExistingSubmission == null
            ? "Đã nộp bài thành công."
            : "Đã gửi phiên bản mới thành công.";

        await LoadCompetitionContextAsync();
        await LoadExistingSubmissionAsync();

        if (ExistingSubmission?.LatestVersion != null)
        {
            Input.Title = ExistingSubmission.LatestVersion.Title;
            Input.Summary = ExistingSubmission.LatestVersion.Summary;
            Input.SourceCodeUrl = ExistingSubmission.LatestVersion.SourceCodeUrl;
            Input.DemoUrl = ExistingSubmission.LatestVersion.DemoUrl;
            Input.ReleaseNotes = ExistingSubmission.LatestVersion.ReleaseNotes;
        }

        return Page();
    }

    private async Task LoadCompetitionContextAsync()
    {
        try
        {
            var client = CreateAuthedBeClient();

            var res = await client.GetAsync(
                BuildBeUrl($"/api/competitions/{CompetitionId}/auth/detail"));

            if (!res.IsSuccessStatusCode)
            {
                Error = $"Tải cạnh tranh không thành công: {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}";
                return;
            }

            var competition = await res.Content.ReadFromJsonAsync<CompetitionContextVm>();
            if (competition == null) return;

            CompetitionTitle = competition.Title ?? "Nộp hồ sơ dự thi";
            SubmissionOpenUtc = competition.SubmissionOpenAt;
            SubmissionDeadlineUtc = competition.SubmissionCloseAt;
            SubmissionDriveUrl = NormalizeHttpUrlToNull(competition.SubmissionDriveUrl);
            ParticipantStatus = competition.UserRegistrationStatus;

            if (!string.IsNullOrWhiteSpace(competition.ParticipationModeCode))
            {
                IsTeamCompetition = string.Equals(
                    competition.ParticipationModeCode, "TEAM", StringComparison.OrdinalIgnoreCase);
            }
        }
        catch (Exception ex)
        {
            Error = $"Không thể tải thông tin cuộc thi: {ex.Message}";
        }
    }

    private async Task LoadExistingSubmissionAsync()
    {
        try
        {
            var client = CreateAuthedBeClient();

            var res = await client.GetAsync(
                BuildBeUrl($"/api/submission/my?competitionId={CompetitionId}"));

            if (res.StatusCode == HttpStatusCode.NotFound)
            {
                ExistingSubmission = null;
                return;
            }

            if (!res.IsSuccessStatusCode)
            {
                ExistingSubmission = null;
                Error = $"Tải gửi không thành công: {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}";
                return;
            }

            ExistingSubmission = await res.Content.ReadFromJsonAsync<SubmissionResponseVm>();

            if (!string.IsNullOrWhiteSpace(ExistingSubmission?.CompetitionTitle))
            {
                CompetitionTitle = ExistingSubmission!.CompetitionTitle;
            }
        }
        catch (Exception ex)
        {
            ExistingSubmission = null;
            Error = $"Không thể kết nối đến máy chủ: {ex.Message}";
        }
    }

    private HttpClient CreateAuthedBeClient()
    {
        var client = _http.CreateClient("BE");

        var token = Request.Cookies["access_token"];
        if (!string.IsNullOrWhiteSpace(token))
        {
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    private string BuildBeUrl(string path)
    {
        return $"{_apiBaseUrl}{path}";
    }

    private async Task LoadTeamRoleAsync()
    {
        try
        {
            var client = CreateAuthedBeClient();
            var res = await client.GetAsync(
                BuildBeUrl($"/api/submission/team-role?competitionId={CompetitionId}"));

            if (res.IsSuccessStatusCode)
            {
                var teamRole = await res.Content.ReadFromJsonAsync<TeamRoleVm>();
                if (teamRole != null)
                {
                    IsTeamCompetition = teamRole.IsTeamCompetition;
                    IsTeamLeader = teamRole.IsLeader;
                }
            }
        }
        catch
        {
            // If we can't load team role, default to allowing submission (individual mode)
            IsTeamCompetition = false;
            IsTeamLeader = false;
        }
    }

    private static string? NormalizeEmptyToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string? NormalizeHttpUrlToNull(string? value)
    {
        var normalized = NormalizeEmptyToNull(value);
        if (normalized is null)
        {
            return null;
        }

        if (Uri.TryCreate(normalized, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return uri.AbsoluteUri;
        }

        // Accept values like "drive.google.com/drive/folders/..." and normalize to https.
        if (!normalized.Contains("://", StringComparison.Ordinal)
            && Uri.TryCreate($"https://{normalized}", UriKind.Absolute, out uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return uri.AbsoluteUri;
        }

        return null;
    }

    private static async Task<string> ExtractErrorMessageAsync(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync();

        if (string.IsNullOrWhiteSpace(body))
        {
            return $"Request failed: {(int)res.StatusCode} {res.StatusCode}";
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("message", out var msg))
            {
                return msg.GetString() ?? body;
            }
        }
        catch
        {
        }

        return $"Request failed: {(int)res.StatusCode} {res.StatusCode}. {body}";
    }

    public class CompetitionContextVm
    {
        public Guid CompetitionId { get; set; }
        public string? Title { get; set; }
        public DateTime? SubmissionOpenAt { get; set; }
        public DateTime? SubmissionCloseAt { get; set; }
        public string? SubmissionDriveUrl { get; set; }
        public string? UserRegistrationStatus { get; set; }
        public string? ParticipationModeCode { get; set; }
    }

    public class SubmissionInputVm
    {
        public Guid CompetitionId { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Summary { get; set; }

        [Url(ErrorMessage = "Trường Source Code URL không phải là một đường dẫn URL hợp lệ (phải bắt đầu bằng http, https, hoặc ftp).")]
        [StringLength(1000)]
        public string? SourceCodeUrl { get; set; }

        [Url(ErrorMessage = "Trường Demo URL không phải là một đường dẫn URL hợp lệ (phải bắt đầu bằng http, https, hoặc ftp).")]
        [StringLength(1000)]
        public string? DemoUrl { get; set; }

        [StringLength(500)]
        public string? ReleaseNotes { get; set; }
    }

    public class SubmissionResponseVm
    {
        public Guid SubmissionId { get; set; }
        public Guid CompetitionId { get; set; }
        public string CompetitionTitle { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string StatusCode { get; set; } = string.Empty;
        public int LastVersionNumber { get; set; }
        public DateTime? LatestSubmittedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public SubmissionVersionVm? LatestVersion { get; set; }
    }

    public class SubmissionVersionVm
    {
        public Guid SubmissionVersionId { get; set; }
        public int VersionNumber { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Summary { get; set; }
        public string? SourceCodeUrl { get; set; }
        public string? DemoUrl { get; set; }
        public string? ReleaseNotes { get; set; }
        public bool IsValid { get; set; }
        public bool IsLate { get; set; }
        public DateTime SubmittedAt { get; set; }
        public string? VersionLabel { get; set; }
    }

    public class TeamRoleVm
    {
        public bool IsTeamCompetition { get; set; }
        public bool IsInTeam { get; set; }
        public bool IsLeader { get; set; }
        public Guid? TeamId { get; set; }
    }
}
