using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Public.News;

public class IndexModel : PageModel
{
    private readonly IPublicPostApiClient _postApiClient;

    public IndexModel(IPublicPostApiClient postApiClient)
    {
        _postApiClient = postApiClient;
    }

    public List<PublicPostResponseVm> Posts { get; set; } = new();
    public bool IsLoggedIn { get; set; }

    [BindProperty(SupportsGet = true)]
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 6;
    public int TotalPages { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        IsLoggedIn = Request.Cookies.ContainsKey("access_token") || 
                     Request.Cookies.ContainsKey("AccessToken") || 
                     Request.Cookies.ContainsKey("jwt");

        try
        {
            var posts = await _postApiClient.GetPublishedPostsAsync();
            var sortedPosts = posts.OrderByDescending(p => p.PublishedAt ?? p.CreatedAt).ToList();

            TotalPages = (int)Math.Ceiling(sortedPosts.Count / (double)PageSize);
            if (PageIndex < 1) PageIndex = 1;
            if (TotalPages > 0 && PageIndex > TotalPages) PageIndex = TotalPages;

            Posts = sortedPosts.Skip((PageIndex - 1) * PageSize).Take(PageSize).ToList();
        }
        catch
        {
            // Suppress API errors on the public news page, just show empty list
        }

        return Page();
    }
}
