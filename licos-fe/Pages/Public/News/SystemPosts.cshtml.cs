using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Public.News;

public class SystemPostsModel : PageModel
{
    private readonly IPublicPostApiClient _postApiClient;

    public SystemPostsModel(IPublicPostApiClient postApiClient)
    {
        _postApiClient = postApiClient;
    }

    private const string RoleOrganizer = "ORGANIZER";

    public List<PublicPostResponseVm> Posts { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    // ── Create form ──
    [BindProperty]
    public string CreateTitle { get; set; } = string.Empty;

    [BindProperty]
    public string? CreateExcerpt { get; set; }

    [BindProperty]
    public string CreateContentHtml { get; set; } = string.Empty;

    [BindProperty]
    public string CreateStatusCode { get; set; } = "DRAFT";

    [BindProperty]
    public IFormFile? CreateCoverImage { get; set; }

    // ── Edit form ──
    [BindProperty]
    public Guid EditPostId { get; set; }

    [BindProperty]
    public string EditTitle { get; set; } = string.Empty;

    [BindProperty]
    public string? EditExcerpt { get; set; }

    [BindProperty]
    public string EditContentHtml { get; set; } = string.Empty;

    [BindProperty]
    public string EditStatusCode { get; set; } = "DRAFT";

    [BindProperty]
    public IFormFile? EditCoverImage { get; set; }

    // ── Delete form ──
    [BindProperty]
    public Guid DeletePostId { get; set; }

    // ── Pagination & Statistics ──
    [BindProperty(SupportsGet = true)]
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; }

    public int PublishedCount { get; private set; }
    public int DraftCount { get; private set; }
    public int TotalCount { get; private set; }

    // ────────── GET ──────────
    public async Task<IActionResult> OnGetAsync()
    {
        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Auth/Login");

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
            return RedirectToPage("/Competitions/Browse");

        try
        {
            var rawPosts = await _postApiClient.GetMyPostsAsync(token);

            TotalCount = rawPosts.Count;
            PublishedCount = rawPosts.Count(p => p.StatusCode == "PUBLISHED");
            DraftCount = rawPosts.Count(p => p.StatusCode == "DRAFT");

            var sortedPosts = rawPosts.OrderByDescending(p => p.CreatedAt).ToList();

            TotalPages = (int)Math.Ceiling(sortedPosts.Count / (double)PageSize);
            if (PageIndex < 1) PageIndex = 1;
            if (TotalPages > 0 && PageIndex > TotalPages) PageIndex = TotalPages;

            Posts = sortedPosts.Skip((PageIndex - 1) * PageSize).Take(PageSize).ToList();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }

        return Page();
    }

    // ────────── POST: Create ──────────
    public async Task<IActionResult> OnPostCreateAsync()
    {
        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Auth/Login");

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
            return RedirectToPage("/Competitions/Browse");

        try
        {
            Stream? imageStream = null;
            string? imageFileName = null;

            if (CreateCoverImage != null && CreateCoverImage.Length > 0)
            {
                imageStream = CreateCoverImage.OpenReadStream();
                imageFileName = CreateCoverImage.FileName;
            }

            await _postApiClient.CreatePostAsync(
                CreateTitle,
                CreateContentHtml,
                CreateStatusCode,
                CreateExcerpt,
                imageStream,
                imageFileName,
                token);

            imageStream?.Dispose();

            SuccessMessage = CreateStatusCode == "PUBLISHED" 
                ? "Đăng bài thành công!" 
                : "Lưu bản nháp thành công!";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Tạo bài viết thất bại: {ex.Message}";
        }

        return RedirectToPage();
    }

    // ────────── POST: Update ──────────
    public async Task<IActionResult> OnPostUpdateAsync()
    {
        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Auth/Login");

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
            return RedirectToPage("/Competitions/Browse");

        try
        {
            Stream? imageStream = null;
            string? imageFileName = null;

            if (EditCoverImage != null && EditCoverImage.Length > 0)
            {
                imageStream = EditCoverImage.OpenReadStream();
                imageFileName = EditCoverImage.FileName;
            }

            await _postApiClient.UpdatePostAsync(
                EditPostId,
                EditTitle,
                EditContentHtml,
                EditStatusCode,
                EditExcerpt,
                imageStream,
                imageFileName,
                token);

            imageStream?.Dispose();

            SuccessMessage = EditStatusCode == "PUBLISHED" 
                ? "Đăng bài thành công!" 
                : "Lưu bản nháp thành công!";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Cập nhật bài viết thất bại: {ex.Message}";
        }

        return RedirectToPage();
    }

    // ────────── POST: Delete ──────────
    public async Task<IActionResult> OnPostDeleteAsync()
    {
        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToPage("/Auth/Login");

        if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
            return RedirectToPage("/Competitions/Browse");

        try
        {
            await _postApiClient.DeletePostAsync(DeletePostId, token);
            SuccessMessage = "Xóa bài viết thành công!";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Xóa bài viết thất bại: {ex.Message}";
        }

        return RedirectToPage();
    }

    // ────────── Helpers ──────────
    private string? GetAccessToken() =>
        Request.Cookies["access_token"]
        ?? Request.Cookies["AccessToken"]
        ?? Request.Cookies["jwt"];

    public string GetStatusBadgeClass(string statusCode) =>
        statusCode?.ToUpperInvariant() switch
        {
            "PUBLISHED" => "bg-success",
            "DRAFT" => "bg-secondary",
            _ => "bg-secondary"
        };

    public string GetStatusText(string statusCode) =>
        statusCode?.ToUpperInvariant() switch
        {
            "PUBLISHED" => "Đã xuất bản",
            "DRAFT" => "Bản nháp",
            _ => statusCode ?? "Không xác định"
        };

    public string FormatDate(DateTime? dateTime)
    {
        if (!dateTime.HasValue) return "—";
        return licos_fe.Utilities.TimeZoneDateTimeHelper.Format(dateTime.Value, null, "MMM dd, yyyy");
    }
}
