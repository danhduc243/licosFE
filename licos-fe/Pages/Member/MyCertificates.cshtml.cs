using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;

namespace licos_fe.Pages.Member
{
    public class MyCertificatesModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _config;

        public MyCertificatesModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
            _config = config;
        }

        public string? AccessToken { get; set; }
        public string BackendUrl { get; set; } = "";
        
        [BindProperty(SupportsGet = true)]
        public Guid? UserId { get; set; }
        public string? TargetUserName { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
            AccessToken = token;
            BackendUrl = _config["Api:BaseUrl"] ?? "https://localhost:7097";

            if (UserId.HasValue)
            {
                // Try to get target user name for the title
                var client = !string.IsNullOrEmpty(token) ? GetAuthenticatedClient() : _httpClientFactory.CreateClient("BackendAPI");
                try
                {
                    var profileRes = await client.GetAsync($"api/User/profile?id={UserId}");
                    if (profileRes.IsSuccessStatusCode)
                    {
                        var profile = await profileRes.Content.ReadFromJsonAsync<dynamic>();
                        TargetUserName = profile?.fullName;
                    }
                }
                catch { /* Silent fail if profile fetch fails */ }
            }
            else if (string.IsNullOrEmpty(token))
            {
                return RedirectToPage("/Auth/Login");
            }

            return Page();
        }

        public async Task<IActionResult> OnGetMyCertificatesAsync()
        {
            var client = GetAuthenticatedClient();
            var res = await client.GetAsync("api/certificates/my");

            if (!res.IsSuccessStatusCode)
                return StatusCode((int)res.StatusCode);

            var data = await res.Content.ReadFromJsonAsync<object>();
            return new JsonResult(data);
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];

            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }
    }
}
