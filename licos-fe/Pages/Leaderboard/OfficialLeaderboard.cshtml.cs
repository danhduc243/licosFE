using licos_fe.DTOs.Leaderboard;
using licos_fe.Auth;
using licos_fe.Pages.Organizer.Finalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using System.Text.Json;

namespace licos_fe.Pages.Leaderboard
{
    public class OfficialLeaderboardModel(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<CompetitionFinalizationModel> logger
    ) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<CompetitionFinalizationModel> _logger = logger;

        [BindProperty(SupportsGet = true)]
        public Guid CompetitionId { get; set; }

        public string CompetitionName { get; set; }
        public int TotalParticipants { get; set; }
        public string ParticipationModeCode { get; set; } = "";
        public List<OfficialLeaderboardDto> Leaderboard { get; set; } = new();
        public string EvaluationModeCode { get; set; } = "";
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public bool HasMore { get; set; }
        public async Task<IActionResult> OnGetAsync(Guid competitionId)
        {
            CompetitionId = competitionId;
            var client = GetAuthenticatedClient();

            try
            {
                var res = await client.GetAsync($"api/publishresult/competition/{competitionId}/leaderboard?page=1&pageSize=10");

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = await res.Content.ReadAsStringAsync();
                    return Page();
                }

                var raw = await res.Content.ReadAsStringAsync();
                _logger.LogInformation("RAW JSON: {raw}", raw);

                var response = JsonSerializer.Deserialize<PublicLeaderboardResponseDto>(raw, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                
                CompetitionName = response?.CompetitionName ?? "";
                TotalParticipants = response?.TotalParticipants ?? 0;
                Leaderboard = response?.Leaderboard ?? new();
                EvaluationModeCode = response?.Leaderboard?.FirstOrDefault()?.EvaluationModeCode ?? "";
                ParticipationModeCode = response?.ParticipationModeCode ?? "";
                Page = response?.Page ?? 1;
                PageSize = response?.PageSize ?? 10;
                HasMore = response?.HasMore ?? false;

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gọi API bảng xếp hạng");
                TempData["ErrorMessage"] = "Không thể tải bảng xếp hạng.";
            }

            return Page();
        }

        public async Task<IActionResult> OnGetSearchAsync(Guid competitionId, string? search)
        {
            var client = GetAuthenticatedClient();

            var url = $"api/publishresult/competition/{competitionId}/leaderboard?page=1&pageSize=10";

            if (!string.IsNullOrWhiteSpace(search))
            {
                url += $"&search={Uri.EscapeDataString(search)}";
            }

            var res = await client.GetAsync(url);

            if (!res.IsSuccessStatusCode)
                return new JsonResult(new List<OfficialLeaderboardDto>());

            var data = await res.Content.ReadFromJsonAsync<PublicLeaderboardResponseDto>();

            return new JsonResult(data);
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        private RedirectResult RedirectToLogin()
        {
            var returnUrl = $"{Request.Path}{Request.QueryString}";
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }
    }
}
