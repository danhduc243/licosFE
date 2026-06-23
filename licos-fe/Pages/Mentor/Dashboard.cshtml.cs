using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Mentor
{
    public class DashboardModel : PageModel
    {
        public void OnGet()
        {
            ViewData["RoleBadge"] = "MENTOR_EVAL";
            ViewData["Title"] = "Mentor Workspace";
        }
    }
}
