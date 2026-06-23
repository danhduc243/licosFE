using licos_fe.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using System.Text.Json;

namespace licos_fe.Pages.Organizer.Awards
{
    public class AwardCeremonyModel(
        IHttpClientFactory httpClientFactory,
        ILogger<AwardCeremonyModel> logger
    ) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly ILogger<AwardCeremonyModel> _logger = logger;

        [BindProperty(SupportsGet = true)]
        public string CompetitionId { get; set; } = "";

        public string AwardsJson { get; set; } = "[]";
        public string PrizesJson { get; set; } = "[]";
        public string CompetitionName { get; set; } = "";
        public string CurrentUserJson { get; set; } = "{}";
        public string AccessToken { get; set; } = "";

        public async Task<IActionResult> OnGetAsync(string competitionId)
        {
            if (string.IsNullOrEmpty(competitionId))
                return RedirectToPage("/Organizer/Awards/AwardsManagement");

            CompetitionId = competitionId;

            var client = GetAuthenticatedClient();
            if (client == null) return RedirectToLogin();

            try
            {
                // 0. Get current user profile
                var userRes = await client.GetAsync("/api/User/profile");
                if (userRes.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (userRes.IsSuccessStatusCode)
                {
                    CurrentUserJson = await userRes.Content.ReadAsStringAsync();
                }

                // 1. Get prize awards for competition
                var awardsRes = await client.GetAsync($"/api/Prize/awards/{competitionId}");
                if (awardsRes.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (awardsRes.IsSuccessStatusCode)
                {
                    var body = await awardsRes.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(body);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("data", out var dataProp))
                        AwardsJson = dataProp.GetRawText();
                    else if (root.TryGetProperty("Data", out var dataPropPascal))
                        AwardsJson = dataPropPascal.GetRawText();
                    else
                        AwardsJson = body;
                }

                // 2. Get prizes for competition (for MonetaryValue, Description)
                var prizesRes = await client.GetAsync($"/api/Prize/competition/{competitionId}");
                if (prizesRes.IsSuccessStatusCode)
                {
                    var body = await prizesRes.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(body);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("data", out var dataProp))
                        PrizesJson = dataProp.GetRawText();
                    else if (root.TryGetProperty("Data", out var dataPropPascal))
                        PrizesJson = dataPropPascal.GetRawText();
                    else
                        PrizesJson = body;
                }

                // 3. Get competition name
                var compRes = await client.GetAsync($"/api/competitions/{competitionId}");
                if (compRes.IsSuccessStatusCode)
                {
                    var body = await compRes.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(body);
                    var root = doc.RootElement;

                    // Try to get nested data
                    if (root.TryGetProperty("data", out var dataProp))
                        root = dataProp;
                    else if (root.TryGetProperty("Data", out var dataPropPascal))
                        root = dataPropPascal;

                    if (root.TryGetProperty("title", out var titleProp))
                        CompetitionName = titleProp.GetString() ?? "";
                    else if (root.TryGetProperty("Title", out var titlePropPascal))
                        CompetitionName = titlePropPascal.GetString() ?? "";
                }

                AccessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext) ?? "";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading AwardCeremony page for competition {CompetitionId}", competitionId);
                TempData["ErrorMessage"] = "Không thể tải dữ liệu trang trao giải.";
            }

            return Page();
        }

        private HttpClient? GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (string.IsNullOrEmpty(token))
                return null;

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            return client;
        }

        private RedirectResult RedirectToLogin()
        {
            var returnUrl = $"{Request.Path}{Request.QueryString}";
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }
    }
}
