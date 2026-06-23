using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.DTOs;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;

namespace licos_fe.Pages.Profile;

public class ProfileModel : PageModel
{
    private readonly IProfileApiClient _profileApi;

    public ProfileModel(IProfileApiClient profileApi)
    {
        _profileApi = profileApi;
    }

    [BindProperty(SupportsGet = true)]
    public Guid? Id { get; set; }

    public bool IsViewingOtherUser { get; set; }

    // Display properties
    public string? AvatarUrl { get; set; }
    public string? Status { get; set; }
    public string? Role { get; set; }
    public string? BackgroundUrl { get; set; }

    // Upload properties
    [BindProperty]
    public IFormFile? BackgroundFile { get; set; }

    // Editable properties
    [BindProperty]
    [Required(ErrorMessage = "Tên đầy đủ không được để trống.")]
    public string? FullName { get; set; }

    [BindProperty]
    public string? Email { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Số điện thoại không được để trống.")]
    [RegularExpression(@"^[0-9+]*$", ErrorMessage = "Số điện thoại chỉ được chứa chữ số và dấu cộng (+).")]
    [StringLength(12, ErrorMessage = "Số điện thoại không được vượt quá 12 ký tự.")]
    public string? Contact { get; set; }

    [BindProperty]
    public bool IsContactPublic { get; set; }

    public bool IsOnline { get; set; }

    // Messages
    [TempData]
    public string? SuccessMessage { get; set; }
    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrEmpty(token))
            return RedirectToPage("/Auth/Login");

        try
        {
            var handler = new JwtSecurityTokenHandler();
            var jwt = handler.ReadJwtToken(token);
            var userIdStr = jwt.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            
            if (Id.HasValue && Guid.TryParse(userIdStr, out var currentUserId) && Id.Value != currentUserId)
            {
                IsViewingOtherUser = true;
            }

            var profile = await _profileApi.GetProfileAsync(token, Id);
            if (profile == null)
            {
                ErrorMessage = "Không tìm thấy thông tin hồ sơ.";
                return Page();
            }

            MapFromDto(profile);        

        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi khi tải hồ sơ: {ex.Message}";
        }

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateProfileAsync()
    {
        var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrEmpty(token))
            return RedirectToPage("/Auth/Login");

        if (!ModelState.IsValid)
        {
            ErrorMessage = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Dữ liệu không hợp lệ.";
            return RedirectToPage();
        }

        try
        {
            var existingProfile = await _profileApi.GetProfileAsync(token);
            if (existingProfile != null)
            {
                bool hasChanged = existingProfile.FullName != FullName ||
                                  existingProfile.Email != Email ||
                                  (existingProfile.Contact ?? "") != (Contact ?? "") ||
                                  existingProfile.IsContactPublic != IsContactPublic;

                if (!hasChanged)
                {
                    ErrorMessage = "Bạn chưa thay đổi dữ liệu nào.";
                    return RedirectToPage();
                }
            }

            var dto = new UpdateProfileRequestDto
            {
                FullName = FullName,
                Email = Email,
                Contact = Contact,
                IsContactPublic = IsContactPublic
            };

            var profile = await _profileApi.UpdateProfileAsync(token, dto);
            if (profile != null)
            {
                MapFromDto(profile);
                SuccessMessage = "Cập nhật hồ sơ thành công!";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi khi cập nhật hồ sơ: {ex.Message}";
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUploadBackgroundAsync()
    {
        var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        if (string.IsNullOrEmpty(token))
            return RedirectToPage("/Auth/Login");

        if (BackgroundFile == null || BackgroundFile.Length == 0)
        {
            ErrorMessage = "Vui lòng chọn một file ảnh hợp lệ.";
            return RedirectToPage();
        }

        try
        {
            var url = await _profileApi.UploadBackgroundAsync(token, BackgroundFile);
            SuccessMessage = "Cập nhật ảnh bìa thành công!";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Lỗi khi tải lên ảnh bìa: {ex.Message}";
        }

        return RedirectToPage();
    }

    private void MapFromDto(UserProfileDto profile)
    {
        FullName = profile.FullName;
        Email = profile.Email;
        AvatarUrl = profile.AvatarUrl;
        BackgroundUrl = profile.BackgroundUrl;
        Status = profile.Status;
        Contact = profile.Contact;
        IsOnline = profile.IsOnline;
        IsContactPublic = profile.IsContactPublic;
        Role = profile.Roles.Count > 0
            ? string.Join(", ", profile.Roles)
            : "Member";
    }
}
