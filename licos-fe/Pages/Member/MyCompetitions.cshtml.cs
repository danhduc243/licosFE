using licos_fe.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Organizer.Submission
{
    public class MyCompetitionsModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, ILogger<HomesModel> logger) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<HomesModel> _logger = logger;

        [BindProperty(SupportsGet = true)]
        public Guid? UserId { get; set; }

        public bool IsViewingOtherUser { get; set; }

        public void OnGet()
        {
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (!string.IsNullOrEmpty(token))
            {
                var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                var jwt = handler.ReadJwtToken(token);
                var userIdStr = jwt.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

                if (UserId.HasValue && Guid.TryParse(userIdStr, out var currentUserId) && UserId.Value != currentUserId)
                {
                    IsViewingOtherUser = true;
                }
            }
        }

        public async Task<IActionResult> OnGetMyCompetitionsAsync()
        {
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (string.IsNullOrEmpty(token))
                return RedirectToLogin();

            var client = GetAuthenticatedClient();

            var url = UserId.HasValue
                ? $"api/score/my-competitions?userId={UserId.Value}"
                : "api/score/my-competitions";

            var res = await client.GetAsync(url);

            if (!res.IsSuccessStatusCode)
                return StatusCode((int)res.StatusCode);

            var data = await res.Content.ReadFromJsonAsync<object>();

            return new JsonResult(data);
        }

        public async Task<IActionResult> OnGetScoreAsync(Guid competitionId)
        {
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (string.IsNullOrEmpty(token))
                return RedirectToLogin();

            var client = GetAuthenticatedClient();

            var url = UserId.HasValue
                ? $"api/score/my-competitions/{competitionId}?userId={UserId.Value}"
                : $"api/score/my-competitions/{competitionId}";

            var res = await client.GetAsync(url);

            if (!res.IsSuccessStatusCode)
                return StatusCode((int)res.StatusCode);

            var data = await res.Content.ReadFromJsonAsync<object>();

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
