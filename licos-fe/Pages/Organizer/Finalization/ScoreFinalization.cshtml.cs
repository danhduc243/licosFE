using licos_fe.Auth;
using licos_fe.DTOs.ScoreFinalize;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using System.Text.Json;

namespace licos_fe.Pages.Organizer.Finalization
{
    public class ScoreFinalizationModel(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<CompetitionFinalizationModel> logger
    ) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<CompetitionFinalizationModel> _logger = logger;

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        [BindProperty(SupportsGet = true)]
        public Guid CompetitionId { get; set; }
        public FinalizePreviewDto Data { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(Guid competitionId)
        {
            CompetitionId = competitionId;
            var client = GetAuthenticatedClient();

            try
            {
                var res = await client.GetAsync($"/api/ScoreFinalization/finalize-preview/{competitionId}");

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    var errorMessage = await ExtractErrorMessage(res, "Không thể tải dữ liệu.");
                    TempData["ErrorMessage"] = errorMessage;
                    return Page();
                }

                Data = await res.Content.ReadFromJsonAsync<FinalizePreviewDto>() ?? new();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải bản xem trước điểm số");
                TempData["ErrorMessage"] = "Không thể tải dữ liệu.";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostFinalizeAsync(Guid competitionId)
        {
            var client = GetAuthenticatedClient();

            try
            {
                var res = await client.PostAsync($"/api/ScoreFinalization/competition/{competitionId}", null);

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    var errorMessage = await ExtractErrorMessage(res, "Có lỗi xảy ra khi hoàn tất.");
                    TempData["ErrorMessage"] = errorMessage;
                    return RedirectToPage(new { competitionId });
                }

                TempData["SuccessMessage"] = "Hoàn tất điểm số cuộc thi thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi hoàn tất điểm số");
                TempData["ErrorMessage"] = "Hoàn tất điểm số thất bại!";
            }

            return RedirectToPage("/Organizer/Leaderboard/Index", new { competitionId });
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

        private async Task<string> ExtractErrorMessage(HttpResponseMessage res, string defaultMessage)
        {
            var raw = await res.Content.ReadAsStringAsync();

            try
            {
                // Parse theo DTO
                var apiError = JsonSerializer.Deserialize<ApiErrorDto>(raw, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (apiError != null && !string.IsNullOrWhiteSpace(apiError.Message))
                    return apiError.Message;

                // fallback parse JSON
                var json = JsonDocument.Parse(raw);

                if (json.RootElement.TryGetProperty("message", out var msg))
                    return msg.GetString() ?? defaultMessage;

                if (json.RootElement.TryGetProperty("title", out var title))
                    return title.GetString() ?? defaultMessage;

                return raw;
            }
            catch
            {
                return raw;
            }
        }
    }
}
