using licos_fe.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using System.Text.Json;

namespace licos_fe.Pages.Organizer.Awards
{
    public class AwardsManagementModel(
        IHttpClientFactory httpClientFactory,
        ILogger<AwardsManagementModel> logger
    ) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly ILogger<AwardsManagementModel> _logger = logger;

        // This page doesn't use a route competitionId — it lists all AWARDING competitions
        public string CompetitionsJson { get; set; } = "[]";
        public string CurrentUserJson { get; set; } = "{}";
        public string AccessToken { get; set; } = "";

        public async Task<IActionResult> OnGetAsync()
        {
            var client = GetAuthenticatedClient();
            if (client == null) return RedirectToLogin();

            try
            {
                // 1. Get current user profile
                var userRes = await client.GetAsync("/api/User/profile");
                if (userRes.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (userRes.IsSuccessStatusCode)
                {
                    CurrentUserJson = await userRes.Content.ReadAsStringAsync();
                }

                // 2. Get all awarding competitions managed by current organizer
                var compRes = await client.GetAsync("/api/competitions?status=AWARDING");   
                var awardedRes = await client.GetAsync("/api/competitions?status=AWARDED");

                var allComps = new List<JsonElement>();

                // Parse AWARDING competitions
                if (compRes.IsSuccessStatusCode)
                {
                    var body = await compRes.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(body);

                    var root = doc.RootElement;
                    if (root.ValueKind == JsonValueKind.Object)
                    {
                        if (root.TryGetProperty("data", out var dataProp)) 
                            root = dataProp;
                        else if (root.TryGetProperty("Data", out var dataPropPascal))
                            root = dataPropPascal;
                    }

                    if (root.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var comp in root.EnumerateArray())
                        {
                            allComps.Add(comp.Clone());
                        }
                    }
                }

                // Parse AWARDED competitions
                if (awardedRes.IsSuccessStatusCode)
                {
                    var body = await awardedRes.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(body);

                    var root = doc.RootElement;
                    if (root.ValueKind == JsonValueKind.Object)
                    {
                        if (root.TryGetProperty("data", out var dataProp)) 
                            root = dataProp;
                        else if (root.TryGetProperty("Data", out var dataPropPascal))
                            root = dataPropPascal;
                    }

                    if (root.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var comp in root.EnumerateArray())
                        {
                            allComps.Add(comp.Clone());
                        }
                    }
                }

                CompetitionsJson = JsonSerializer.Serialize(allComps);

                // Store token for JS fetch calls
                AccessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext) ?? "";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading AwardsManagement page data");
                TempData["ErrorMessage"] = "Cannot load data.";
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
