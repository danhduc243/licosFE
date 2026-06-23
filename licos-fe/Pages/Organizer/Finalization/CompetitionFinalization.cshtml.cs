using licos_fe.Auth;
using licos_fe.DTOs.FinalizeCompetition;
using licos_fe.DTOs.ScoreFinalize;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;

namespace licos_fe.Pages.Organizer.Finalization
{
    public class CompetitionFinalizationModel(
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<CompetitionFinalizationModel> logger
    ) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<CompetitionFinalizationModel> _logger = logger;

        private const string BaseUrl = "api/finalizecompetitions";

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }
        [BindProperty(SupportsGet = true)]
        public Guid CompetitionId { get; set; }
        public FinalizeReportDto Data { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(Guid competitionId)
        {
            CompetitionId = competitionId;
            var client = GetAuthenticatedClient();

            try
            {
                var url = $"{BaseUrl}/finalize-competition-preview/{competitionId}";
                var res = await client.GetAsync(url);

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    try
                    {
                        var error = await res.Content.ReadFromJsonAsync<ApiErrorDto>();
                        TempData["ErrorMessage"] = error?.Message ?? "Load thất bại.";
                    }
                    catch
                    {
                        TempData["ErrorMessage"] = await res.Content.ReadAsStringAsync();
                    }
                    return Page();
                }

                Data = await res.Content.ReadFromJsonAsync<FinalizeReportDto>()
                       ?? new FinalizeReportDto();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải bản xem trước cuối cùng");
                TempData["ErrorMessage"] = "Không thể tải dữ liệu.";
            }

            return Page();
        }
        public async Task<IActionResult> OnPostFinalizeAsync()
        {
            var competitionId = CompetitionId;

            if (competitionId == Guid.Empty)
            {
                TempData["ErrorMessage"] = "Competition ID không hợp lệ.";
                return RedirectToPage(new { competitionId });
            }

            var client = GetAuthenticatedClient();

            try
            {
                var url = $"{BaseUrl}/competition/{competitionId}";
                var res = await client.PostAsync(url, null);

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    try
                    {
                        var error = await res.Content.ReadFromJsonAsync<ApiErrorDto>();
                        TempData["ErrorMessage"] = error?.Message ?? "Có lỗi xảy ra từ server.";
                    }
                    catch
                    {
                        TempData["ErrorMessage"] = "Không đọc được lỗi từ server.";
                    }

                    return RedirectToPage(new { competitionId });
                }

                TempData["SuccessMessage"] = "Kết thúc cuộc thi thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi kết thúc cuộc thi");
                TempData["ErrorMessage"] = "Kết thúc cuộc thi thất bại.";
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