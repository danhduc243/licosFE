using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace licos_fe.Pages.Organizer.Certificates;

public class IndexModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IConfiguration _config;

    public IndexModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
        _config = config;
    }

    [BindProperty(SupportsGet = true)]
    public Guid? CompetitionId { get; set; }

    public List<CertificateTemplateDto> Templates { get; set; } = new();
    public string? AccessToken { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
        AccessToken = token;

        var client = GetAuthenticatedClient();
        
        // Note: Currently BE lists templates by user, but we might want to filter by competition eventually.
        // For now, let's fetch templates created by the user.
        try
        {
            var response = await client.GetAsync("/api/certificates/templates");
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return RedirectToPage("/Auth/Login", new { returnUrl = Request.Path });
            }

            if (response.IsSuccessStatusCode)
            {
                Templates = await response.Content.ReadFromJsonAsync<List<CertificateTemplateDto>>() ?? new();
            }
        }
        catch (Exception)
        {
            // Handle error
        }

        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid templateId)
    {
        var client = GetAuthenticatedClient();
        var response = await client.DeleteAsync($"/api/certificates/templates/{templateId}");
        
        if (response.IsSuccessStatusCode)
        {
            TempData["SuccessMessage"] = "Certificate template deleted successfully.";
            return RedirectToPage(new { competitionId = CompetitionId });
        }

        TempData["ErrorMessage"] = "Failed to delete template.";
        return RedirectToPage(new { competitionId = CompetitionId });
    }

    private HttpClient GetAuthenticatedClient()
    {
        var client = _httpClientFactory.CreateClient("BackendAPI");
        var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
        if (!string.IsNullOrEmpty(token))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return client;
    }
}

public class CertificateTemplateDto
{
    public Guid CertificateTemplateId { get; set; }
    public string TemplateName { get; set; } = null!;
    public string? Description { get; set; }
    public string? BackgroundImageUrl { get; set; }
    public bool IsLocked { get; set; }
}
