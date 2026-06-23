using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using licos_fe.Auth;

namespace licos_fe.Pages.Member
{
    public class CertificateDetailModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _config;

        public CertificateDetailModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
            _config = config;
        }

        [BindProperty(Name = "code", SupportsGet = true)]
        public string Code { get; set; } = null!;

        public string? AccessToken { get; set; }
        public string BackendUrl { get; set; } = "";

        [BindProperty(Name = "fromUserId", SupportsGet = true)]
        public Guid? FromUserId { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (string.IsNullOrEmpty(Code))
                return RedirectToPage("/Member/MyCertificates");

            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
            AccessToken = token;
            BackendUrl = _config["Api:BaseUrl"] ?? "https://localhost:7097";

            // Guests are allowed to view the page (the BE handles the individual certificate authorization)
            return Page();
        }

        public async Task<IActionResult> OnGetDetailAsync()
        {
            var client = GetAuthenticatedClient();
            var res = await client.GetAsync($"api/certificates/detail/{Code}");

            if (!res.IsSuccessStatusCode)
                return StatusCode((int)res.StatusCode);

            var data = await res.Content.ReadFromJsonAsync<object>();
            return new JsonResult(data);
        }

        public async Task<IActionResult> OnGetDownloadPdfAsync()
        {
            var client = GetAuthenticatedClient();
            var res = await client.GetAsync($"api/certificates/{Code}/download-pdf");

            if (!res.IsSuccessStatusCode)
                return StatusCode((int)res.StatusCode);

            var bytes = await res.Content.ReadAsByteArrayAsync();
            return File(bytes, "application/pdf", $"certificate-{Code}.pdf");
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }
    }
}
