using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Headers;
using System.Text.Json;

namespace licos_fe.Pages.Organizer.Certificates;

public class TemplateModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IConfiguration _config;

    public TemplateModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _httpContextAccessor = httpContextAccessor;
        _config = config;
    }

    [BindProperty(SupportsGet = true)]
    public Guid CompetitionId { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid? TemplateId { get; set; }

    public CertificateTemplateDetailDto? TemplateData { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (TemplateId.HasValue && TemplateId != Guid.Empty)
        {
            var client = GetAuthenticatedClient();
            try
            {
                var response = await client.GetAsync($"/api/certificates/templates/{TemplateId}");
                if (response.IsSuccessStatusCode)
                {
                    // Use JsonElement to manually map the BE domain model to our FE DTO
                    // This avoids adding a project reference to licos-be.Models
                    using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                    var root = doc.RootElement;

                    TemplateData = new CertificateTemplateDetailDto
                    {
                        CertificateTemplateId = root.GetProperty("certificateTemplateId").GetGuid(),
                        TemplateName = root.GetProperty("templateName").GetString() ?? "Untitled",
                        IsLocked = root.TryGetProperty("isLocked", out var locked) && locked.GetBoolean()
                    };

                    // Map Background Image URL from direct property
                    if (root.TryGetProperty("backgroundImageUrl", out var bgUrl) && bgUrl.ValueKind != JsonValueKind.Null)
                    {
                        TemplateData.BackgroundImageUrl = bgUrl.GetString();
                    }

                    // Map Fields
                    if (root.TryGetProperty("fields", out var fieldsArr) && fieldsArr.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var f in fieldsArr.EnumerateArray())
                        {
                            TemplateData.Fields.Add(new CertificateFieldDto
                            {
                                FieldName = f.GetProperty("fieldName").GetString() ?? "Unknown",
                                X = f.GetProperty("x").GetDouble(),
                                Y = f.GetProperty("y").GetDouble(),
                                Width = f.TryGetProperty("width", out var w) ? w.GetDouble() : 0,
                                Height = f.TryGetProperty("height", out var h) ? h.GetDouble() : 0,
                                Style = f.GetProperty("style").GetString() ?? "{}"
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error mapping template: {ex.Message}");
            }
        }
        
        return Page();
    }

    public async Task<IActionResult> OnPostPreviewAsync([FromBody] JsonElement payload)
    {
        var client = GetAuthenticatedClient();
        var response = await client.PostAsJsonAsync("/api/certificates/templates/preview", payload);
        
        if (response.IsSuccessStatusCode)
        {
            var bytes = await response.Content.ReadAsByteArrayAsync();
            return File(bytes, "image/jpeg");
        }

        var error = await response.Content.ReadAsStringAsync();
        return BadRequest(error);
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var client = GetAuthenticatedClient();
        
        // We use MultipartFormDataContent to proxy the custom form-data from FE
        var content = new MultipartFormDataContent();

        // Copy form fields
        foreach (var key in Request.Form.Keys)
        {
            content.Add(new StringContent(Request.Form[key]!), key);
        }

        // Copy files
        foreach (var file in Request.Form.Files)
        {
            var fileContent = new StreamContent(file.OpenReadStream());
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            content.Add(fileContent, file.Name, file.FileName);
        }

        HttpResponseMessage response;
        if (TemplateId.HasValue && TemplateId != Guid.Empty)
        {
            response = await client.PutAsync($"/api/certificates/templates/{TemplateId}", content);
        }
        else
        {
            response = await client.PostAsync("/api/certificates/templates", content);
        }

        if (response.IsSuccessStatusCode)
        {
            TempData["SuccessMessage"] = "Lưu bố cục chứng chỉ thành công.";
            return new JsonResult(new { success = true });
        }

        var error = await response.Content.ReadAsStringAsync();
        try
        {
            // If the error is already a JSON (e.g., from Backend API), parse it to avoid double-handling
            var jsonErr = JsonSerializer.Deserialize<JsonElement>(error);
            return BadRequest(jsonErr);
        }
        catch
        {
            // Otherwise, return as a simple message object
            return BadRequest(new { message = error });
        }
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

public class CertificateTemplateDetailDto
{
    public Guid CertificateTemplateId { get; set; }
    public string TemplateName { get; set; } = null!;
    public string? BackgroundImageUrl { get; set; }
    public bool IsLocked { get; set; }
    public List<CertificateFieldDto> Fields { get; set; } = new();
}

public class CertificateFieldDto
{
    public string FieldName { get; set; } = null!;
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public string Style { get; set; } = null!;
}
