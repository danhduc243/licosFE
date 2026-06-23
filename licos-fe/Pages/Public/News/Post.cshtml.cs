using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.RegularExpressions;

namespace licos_fe.Pages.Public.News;

public class PostModel : PageModel
{
    private readonly IPublicPostApiClient _postApiClient;

    public PostModel(IPublicPostApiClient postApiClient)
    {
        _postApiClient = postApiClient;
    }

    public PublicPostResponseVm? PostDetail { get; set; }
    public List<PublicPostResponseVm> RelatedPosts { get; set; } = new();
    public int ReadTimeMinutes { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid? id)
    {
        if (id == null) return RedirectToPage("/Public/News/Index");

        try
        {
            PostDetail = await _postApiClient.GetPostByIdAsync(id.Value);
            
            // Calculate read time (200 words per minute)
            if (!string.IsNullOrWhiteSpace(PostDetail.ContentHtml))
            {
                var textOnly = Regex.Replace(PostDetail.ContentHtml, "<.*?>", string.Empty);
                var wordCount = textOnly.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
                ReadTimeMinutes = Math.Max(1, (int)Math.Ceiling(wordCount / 200.0));
            }
            else
            {
                ReadTimeMinutes = 1;
            }

            // Get related posts (latest 2 excluding current)
            var allPosts = await _postApiClient.GetPublishedPostsAsync();
            RelatedPosts = allPosts
                .Where(p => p.PublicPostId != id.Value)
                .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
                .Take(2)
                .ToList();
        }
        catch
        {
            return RedirectToPage("/Public/News/Index");
        }

        return Page();
    }
}
