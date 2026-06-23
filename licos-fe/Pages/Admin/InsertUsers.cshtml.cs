using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Http;
namespace licos_fe.Pages.Admin;

public class InsertUsersModel : PageModel
{
    private readonly IHttpClientFactory _http;

    public InsertUsersModel(IHttpClientFactory http)
    {
        _http = http;
    }
    [BindProperty] public IFormFile? File { get; set; }          
    [BindProperty] public string DefaultRole { get; set; } = "MEMBER";
    [BindProperty] public string? EmailsRaw { get; set; } = "";
    [BindProperty] public string UserId { get; set; } = "";
    [BindProperty] public string? NewStatus { get; set; }

    public string? Message { get; set; }
    public string? Error { get; set; }

    public List<PendingUserVm> PendingUsers { get; set; } = new();
    public List<AllUserVm> AllUsers { get; set; } = new();
    public List<ApprovalHistoryVm> ApprovalHistoryItems { get; set; } = new();

    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    [BindProperty(SupportsGet = true)] public int PendingPage { get; set; } = 1;
    public int PendingTotalPages { get; set; } = 1;

    // Approval History filters & pagination
    [BindProperty(SupportsGet = true)] public string? HistorySearchEmail { get; set; }
    [BindProperty(SupportsGet = true)] public string? HistoryDateFrom { get; set; }
    [BindProperty(SupportsGet = true)] public string? HistoryDateTo { get; set; }
    [BindProperty(SupportsGet = true)] public string? HistoryStatus { get; set; }
    [BindProperty(SupportsGet = true)] public int HistoryPage { get; set; } = 1;
    public int HistoryTotalPages { get; set; } = 1;

    public async Task OnGetAsync(int page = 1)
    {
        CurrentPage = page;
        await LoadPendingAsync();
        await LoadAllUsersAsync(CurrentPage);
        await LoadApprovalHistoryAsync();
    }

    public async Task<IActionResult> OnPostRefreshAsync()
    {
        await LoadPendingAsync();
        await LoadAllUsersAsync(CurrentPage);
        await LoadApprovalHistoryAsync();
        return Page();
    }

    // POST /api/admin/whitelist
    public async Task<IActionResult> OnPostWhitelistAsync()
    {
        var emails = ParseEmails(EmailsRaw);
        if (emails.Count == 0)
        {
            Error = "Vui lòng nhập ít nhất một địa chỉ email.";
            await LoadPendingAsync();
            await LoadAllUsersAsync(CurrentPage);
            return Page();
        }

        var client = CreateAuthedBeClient();
        var res = await client.PostAsJsonAsync("/api/admin/whitelist", new { emails });

        var body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
        {
            Error = $"Thêm tài khoản thất bại: {(int)res.StatusCode} {res.StatusCode}. {body}";
            await LoadPendingAsync();
            await LoadAllUsersAsync(CurrentPage);
            return Page();
        }

        Message = "Danh sách tài khoản được thêm vào hệ thống thành công.";
        EmailsRaw = "";
        await LoadPendingAsync();
        await LoadAllUsersAsync(CurrentPage);
        await LoadApprovalHistoryAsync();
        return Page();
    }

    // POST /api/admin/users/{id}/approve
    public async Task<IActionResult> OnPostApproveAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId))
        {
            Error = "Thiếu thông tin user id.";
            await LoadPendingAsync();
            return Page();
        }

        var client = CreateAuthedBeClient();
        var res = await client.PostAsync($"/api/admin/users/{UserId}/approve", null);

        if (!res.IsSuccessStatusCode)
            Error = $"Xác thực thất bại: {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}";
        else
            Message = "Đã Xác Thực.";

        await LoadPendingAsync();
        await LoadAllUsersAsync(CurrentPage);
        await LoadApprovalHistoryAsync();
        return Page();
    }
    public async Task<IActionResult> OnPostRejectAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId))
        {
            Error = "Thiếu thông tin user id.";
            await LoadPendingAsync();
            return Page();
        }

        var client = CreateAuthedBeClient();
        var res = await client.PostAsync($"/api/admin/users/{UserId}/reject", null);

        if (!res.IsSuccessStatusCode)
            Error = $"Reject failed: {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}";
        else
            Message = "Từ Chối Thành Công.";

        await LoadPendingAsync();
        await LoadAllUsersAsync(CurrentPage);
        await LoadApprovalHistoryAsync();
        return Page();
    }
    public async Task<IActionResult> OnPostSetStatusAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || string.IsNullOrWhiteSpace(NewStatus))
        {
            Error = "Thiếu thông tin user id hoặc status.";
            await LoadPendingAsync();
            await LoadAllUsersAsync(CurrentPage);
            return Page();
        }

        var client = CreateAuthedBeClient();
        var res = await client.PostAsJsonAsync($"/api/admin/users/{UserId}/set-status", new { status = NewStatus });

        if (!res.IsSuccessStatusCode)
            Error = $"Thay đổi trạng thái thất bại: {(int)res.StatusCode} {await res.Content.ReadAsStringAsync()}";
        else
            Message = $"Thay đổi trạng thái thành công.";

        await LoadPendingAsync();
        await LoadAllUsersAsync(CurrentPage);
        await LoadApprovalHistoryAsync();
        return Page();
    }

    // GET /api/admin/pending-users
    private async Task LoadPendingAsync()
    {
        try
        {
            if (PendingPage < 1) PendingPage = 1;

            var client = CreateAuthedBeClient();
            var json = await client.GetStringAsync($"/api/admin/pending-users?page={PendingPage}&pageSize=10");
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = JsonSerializer.Deserialize<PendingPagedResponse>(json, options);
            if (result != null)
            {
                PendingUsers = result.Items;
                PendingTotalPages = result.TotalPages;
                PendingPage = result.CurrentPage;
            }
        }
        catch
        {
            PendingUsers = new List<PendingUserVm>();
        }
    }

    private HttpClient CreateAuthedBeClient()
    {
        var client = _http.CreateClient("BackendAPI");

        var token = Request.Cookies["access_token"];
        if (!string.IsNullOrWhiteSpace(token))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    private static List<string> ParseEmails(string? raw)
    {
        raw ??= string.Empty;

        return raw
            .Split(new[] { '\n', '\r', ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim().ToLowerInvariant())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();
    }

    public class PendingUserVm
    {
        public string UserId { get; set; } = "";
        public string Email { get; set; } = "";
        public string? FullName { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string? GoogleSub { get; set; }
    }

    private class PendingPagedResponse
    {
        public List<PendingUserVm> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
    }

    public class AllUserVm
    {
        public string UserId { get; set; } = "";
        public string Email { get; set; } = "";
        public string? FullName { get; set; }
        public string Status { get; set; } = "";
        public DateTime? CreatedAt { get; set; }
        public List<string> Roles { get; set; } = new();
    }

    private class AllUsersPagedResponse
    {
        public List<AllUserVm> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
    }

    private async Task LoadAllUsersAsync(int page = 1)
    {
        try
        {
            var client = CreateAuthedBeClient();
            var json = await client.GetStringAsync($"/api/admin/all-users?page={page}&pageSize={PageSize}");
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = JsonSerializer.Deserialize<AllUsersPagedResponse>(json, options);
            if (result != null)
            {
                AllUsers = result.Items;
                TotalPages = result.TotalPages;
                CurrentPage = result.CurrentPage;
            }
        }
        catch
        {
            AllUsers = new List<AllUserVm>();
        }
    }

    private async Task LoadApprovalHistoryAsync()
    {
        try
        {
            if (HistoryPage < 1) HistoryPage = 1;

            var client = CreateAuthedBeClient();

            var qs = $"/api/admin/approval-history?page={HistoryPage}&pageSize=10";
            if (!string.IsNullOrWhiteSpace(HistorySearchEmail))
                qs += $"&email={Uri.EscapeDataString(HistorySearchEmail)}";
            if (!string.IsNullOrWhiteSpace(HistoryDateFrom))
                qs += $"&dateFrom={Uri.EscapeDataString(HistoryDateFrom)}";
            if (!string.IsNullOrWhiteSpace(HistoryDateTo))
                qs += $"&dateTo={Uri.EscapeDataString(HistoryDateTo)}";
            if (!string.IsNullOrWhiteSpace(HistoryStatus))
                qs += $"&action={Uri.EscapeDataString(HistoryStatus)}";

            var json = await client.GetStringAsync(qs);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = JsonSerializer.Deserialize<ApprovalHistoryPagedResponse>(json, options);
            if (result != null)
            {
                ApprovalHistoryItems = result.Items;
                HistoryTotalPages = result.TotalPages;
                HistoryPage = result.CurrentPage;
            }
        }
        catch
        {
            ApprovalHistoryItems = new List<ApprovalHistoryVm>();
        }
    }

    public async Task<IActionResult> OnPostImportAsync()
    {
        if (File == null || File.Length == 0)
        {
            Error = "Hãy chọn một .csv or .xlsx file.";
            await LoadPendingAsync();
            return Page();
        }

        var client = CreateAuthedBeClient();

        using var content = new MultipartFormDataContent();
        using var fileStream = File.OpenReadStream();
        var fileContent = new StreamContent(fileStream);

        fileContent.Headers.ContentType =
            new System.Net.Http.Headers.MediaTypeHeaderValue(File.ContentType ?? "application/octet-stream");

        content.Add(fileContent, "File", File.FileName);

        content.Add(new StringContent(DefaultRole ?? "MEMBER"), "DefaultRole");

        var res = await client.PostAsync("/api/admin/import-users", content);

        var body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
        {
            Error = $"Import thất bại: {(int)res.StatusCode} {res.StatusCode}. {body}";
            await LoadPendingAsync();
            return Page();
        }

        Message = $"Import thành công: {body}";
        await LoadPendingAsync();
        await LoadAllUsersAsync(CurrentPage);
        await LoadApprovalHistoryAsync();
        return Page();
    }

    public class ApprovalHistoryVm
    {
        public string UserEmail { get; set; } = "";
        public string Action { get; set; } = "";
        public DateTime ActionAt { get; set; }
        public DateTime UserCreatedAt { get; set; }
        public string ActionByAdminEmail { get; set; } = "";
    }

    private class ApprovalHistoryPagedResponse
    {
        public List<ApprovalHistoryVm> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
    }
}
