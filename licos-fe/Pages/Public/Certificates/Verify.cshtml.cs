using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Public.Certificates;

public class VerifyModel : PageModel
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;

    public VerifyModel(IHttpClientFactory httpClientFactory, IConfiguration config)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
    }

    [BindProperty(Name = "code", SupportsGet = true)]
    public string Code { get; set; } = null!;

    public string BackendUrl { get; set; } = "";

    public void OnGet()
    {
        BackendUrl = _config["Api:BaseUrl"] ?? "https://localhost:7097";
    }

    public async Task<IActionResult> OnGetVerifyAsync(string code)
    {
        if (string.IsNullOrEmpty(code)) return BadRequest("Mã chứng chỉ không hợp lệ.");

        var client = _httpClientFactory.CreateClient("BackendAPI");
        var res = await client.GetAsync($"api/certificates/verify/{Uri.EscapeDataString(code)}");

        if (!res.IsSuccessStatusCode)
        {
            if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
                return NotFound("Không tìm thấy chứng chỉ với mã này.");
            
            return StatusCode((int)res.StatusCode, "Đã xảy ra lỗi khi xác thực chứng chỉ.");
        }

        var data = await res.Content.ReadFromJsonAsync<object>();
        return new JsonResult(data);
    }
}
