using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages;

public class HomesModel : PageModel
{
    private readonly IPublicPostApiClient _postApiClient;

    public HomesModel(IPublicPostApiClient postApiClient)
    {
        _postApiClient = postApiClient;
    }

    public List<PublicPostResponseVm> FeaturedPosts { get; set; } = new();
    public bool IsLoggedIn { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        IsLoggedIn = Request.Cookies.ContainsKey("access_token") || 
                     Request.Cookies.ContainsKey("AccessToken") || 
                     Request.Cookies.ContainsKey("jwt");

        try
        {
            var posts = await _postApiClient.GetPublishedPostsAsync();
            FeaturedPosts = posts.OrderByDescending(p => p.PublishedAt ?? p.CreatedAt).Take(3).ToList();
        }
        catch
        {
            
        }

        return Page();
    }
}
