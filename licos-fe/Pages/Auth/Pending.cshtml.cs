using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc;

namespace licos_fe.Pages.Auth;

public class PendingModel : PageModel
{
    [TempData]
    public string? PendingMessage { get; set; }

    public string Message { get; set; } =
        "Yêu cầu truy cập của bạn đang chờ xử lý. Vui lòng chờ quản trị viên phê duyệt.";

    public void OnGet()
    {
        if (!string.IsNullOrWhiteSpace(PendingMessage))
            Message = PendingMessage!;
    }
}