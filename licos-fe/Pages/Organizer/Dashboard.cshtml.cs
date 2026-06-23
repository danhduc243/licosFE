using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Organizer
{
    public class DashboardModel : PageModel
    {
        public void OnGet()
        {
            ViewData["RoleBadge"] = "ORGANIZER_OPS";
            ViewData["Title"] = "Organizer Workspace";
        }
    }
}
