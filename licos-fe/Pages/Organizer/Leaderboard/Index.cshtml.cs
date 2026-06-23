using licos_fe.Auth;
using licos_fe.DTOs.Leaderboard;
using licos_fe.DTOs.ScoreFinalize;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;

namespace licos_fe.Pages.Organizer.Leaderboard
{
    public class IndexModel(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<IndexModel> logger
    ) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<IndexModel> _logger = logger;

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        [BindProperty(SupportsGet = true)]
        public Guid CompetitionId { get; set; }

        public List<LeaderboardDto> Leaderboard { get; set; } = new();
        public string EvaluationModeCode { get; set; } = "";
        public LeaderboardDto? First { get; set; }
        public LeaderboardDto? Second { get; set; }
        public LeaderboardDto? Third { get; set; }

        public async Task<IActionResult> OnGetAsync(Guid competitionId)
        {
            CompetitionId = competitionId;
            var client = GetAuthenticatedClient();

            try
            {
                var res = await client.GetAsync($"/api/ScoreFinalization/leaderboard-preview/{competitionId}");

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToPage("/Auth/Login");

                if (!res.IsSuccessStatusCode)
                {
                    try
                    {
                        var apiError = await res.Content.ReadFromJsonAsync<ApiErrorDto>();

                        TempData["ErrorMessage"] = apiError?.Message
                            ?? "Có lỗi xảy ra từ hệ thống.";
                    }
                    catch
                    {
                        TempData["ErrorMessage"] = "Không đọc được lỗi từ server.";
                    }
                    return Page();
                }

                Leaderboard = await res.Content.ReadFromJsonAsync<List<LeaderboardDto>>() ?? new();
                EvaluationModeCode = Leaderboard.FirstOrDefault()?.EvaluationModeCode ?? "";
                var sorted = Leaderboard
                    .Where(x => x.RankNumber != null)
                    .OrderBy(x => x.RankNumber)
                    .ToList();

                First = sorted.ElementAtOrDefault(0);
                Second = sorted.ElementAtOrDefault(1);
                Third = sorted.ElementAtOrDefault(2);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tải bảng xếp hạng thất bại");
                TempData["ErrorMessage"] = "Không thể tải bảng xếp hạng.";
            }

            return Page();
        }

        public async Task<IActionResult> OnGetSearchAsync(Guid competitionId, string? search)
        {
            var client = GetAuthenticatedClient();

            var url = $"/api/ScoreFinalization/leaderboard-preview/{competitionId}";

            if (!string.IsNullOrWhiteSpace(search))
            {
                url += $"?search={Uri.EscapeDataString(search)}";
            }

            var res = await client.GetAsync(url);

            if (!res.IsSuccessStatusCode)
                return new JsonResult(new List<LeaderboardDto>());

            var data = await res.Content.ReadFromJsonAsync<List<LeaderboardDto>>() ?? new();

            return new JsonResult(data);
        }


        public async Task<IActionResult> OnPostPublishAsync(Guid competitionId)
        {
            var client = GetAuthenticatedClient();

            try
            {
                var res = await client.PostAsync($"/api/PublishResult/competition/{competitionId}/publish", null);

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToPage("/Auth/Login");

                if (!res.IsSuccessStatusCode)
                {
                    try
                    {
                        var apiError = await res.Content.ReadFromJsonAsync<ApiErrorDto>();

                        TempData["ErrorMessage"] = string.IsNullOrWhiteSpace(apiError?.Message)
                            ? "Không thể công bố kết quả."
                            : apiError.Message;
                    }
                    catch
                    {
                        TempData["ErrorMessage"] = "Lỗi hệ thống khi công bố kết quả.";
                    }

                    return RedirectToPage(new { competitionId });
                }

                TempData["SuccessMessage"] = "Công bố kết quả thành công!";
                return RedirectToPage(new { competitionId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Hệ thống lỗi khi công bố kết quả.";              
            }

            return RedirectToPage(new { competitionId });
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

