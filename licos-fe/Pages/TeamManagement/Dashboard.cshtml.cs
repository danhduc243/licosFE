using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Threading.Tasks;
using licos_fe.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text.Json;

namespace licos_fe.Pages.TeamManagement
{
    public class DashboardModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _config;

        public DashboardModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
            _config = config;
        }

        public string? AccessToken { get; set; }
        public string BackendUrl { get; set; } = "";

        public TeamDto? TeamData { get; set; }
        
        public bool IsInvitedView { get; set; }
        public Guid CurrentUserId { get; set; }

        public async Task<IActionResult> OnGetAsync(Guid? id, bool isInvited = false)
        {
            IsInvitedView = isInvited;
            // If no ID is provided, typically we'd redirect or show error.
            // For testing, we can provide a default or handle gracefully.
                if (id == null || id == Guid.Empty)
            {
                // In a real app, we might get the user's team from their profile
                // For demonstration, let's assume a hardcoded ID if none is passed, or just return NotFound.
                                TempData["GlobalError"] = "Team ID is required.";
                return RedirectToPage("/Error");
            }

            // Resolve current user from JWT token
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
            AccessToken = token;
            BackendUrl = _config["Api:BaseUrl"] ?? "https://localhost:7097";
            
            Guid? resolvedId = null;

            if (!string.IsNullOrEmpty(token))
            {
                try {
                    var handler = new JwtSecurityTokenHandler();
                    var jwtToken = handler.ReadJwtToken(token);
                    var claim = jwtToken.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)
                             ?? jwtToken.Claims.FirstOrDefault(c => c.Type == "nameid")
                             ?? jwtToken.Claims.FirstOrDefault(c => c.Type == "id");
                    if (claim != null && Guid.TryParse(claim.Value, out var parsedId)) {
                        resolvedId = parsedId;
                    }
                } catch { }
            }

            if (resolvedId == null)
            {
                // In a real app, unauthorized access should be handled (e.g., redirected to login)
                // Dashboard usually requires authentication.
                return RedirectToPage("/Auth/Login", new { returnUrl = Request.Path + Request.QueryString });
            }

            CurrentUserId = resolvedId.Value;

            var client = _httpClientFactory.CreateClient("BackendAPI");
            
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            
            try
            {
                var response = await client.GetAsync($"/api/team/{id}");
                if (response.IsSuccessStatusCode)
                {
                    TeamData = await response.Content.ReadFromJsonAsync<TeamDto>();
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    TempData["GlobalError"] = "Đội thi không tồn tại hoặc đã bị xóa.";
                    return RedirectToPage("/Error");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    // Redirect safely when user is no longer a member
                    TempData["GlobalError"] = "Bạn không còn quyền truy cập vào đội thi này.";
                    return RedirectToPage("/V2/Competitions/List");
                }
                else
                {
                    TempData["GlobalError"] = "Có lỗi xảy ra khi truy xuất thông tin đội thi.";
                    return RedirectToPage("/Error");
                }
            }
            catch (Exception ex)
            {
                if (IsInvitedView)
                {
                    TempData["GlobalError"] = "Bạn không có quyền xem thông tin chi tiết của đội này hoặc lời mời không còn hiệu lực.";
                    return RedirectToPage("/V2/Competitions/Detail");
                }
                // Log and handle
                return RedirectToPage("/Error");
            }

            return Page();
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            return client;
        }

        public async Task<IActionResult> OnPostDeleteTeamAsync([FromForm] Guid teamId, [FromForm] Guid competitionId)
        {
            var client = GetAuthenticatedClient();
            var response = await client.DeleteAsync($"/api/team/{teamId}");
            if (response.IsSuccessStatusCode)
            {
                TempData["GlobalSuccess"] = "Xóa đội thành công.";
                return RedirectToPage("/V2/Competitions/Detail", new { id = competitionId });
            }

            await HandleErrorResponseAsync(response);
            return RedirectToPage(new { id = teamId });
        }

        private async Task HandleErrorResponseAsync(HttpResponseMessage response)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            try
            {
                using var errorDoc = JsonDocument.Parse(errorContent);
                if (errorDoc.RootElement.TryGetProperty("message", out var messageProp))
                {
                    TempData["GlobalError"] = messageProp.GetString();
                }
                else
                {
                    TempData["GlobalError"] = errorContent;
                }
            }
            catch
            {
                TempData["GlobalError"] = errorContent;
            }
        }

        public async Task<IActionResult> OnPostRespondInviteAsync([FromForm] Guid teamId, [FromForm] int state, [FromForm] Guid competitionId)
        {
            var client = GetAuthenticatedClient();
            var response = await client.PostAsJsonAsync($"/api/team/invites/{teamId}/respond", new { state });
            if (!response.IsSuccessStatusCode)
            {
                await HandleErrorResponseAsync(response);
                return RedirectToPage(new { id = teamId });
            }
            
            TempData["GlobalSuccess"] = "Phản hồi lời mời thành công.";
            if (state == 2)
            {
                // If they declined, redirect them away
                return RedirectToPage("/V2/Competitions/Detail", new { id = competitionId });
            }
            return RedirectToPage(new { id = teamId });
        }

        public async Task<IActionResult> OnPostLeaveTeamAsync([FromForm] Guid teamId, [FromForm] Guid competitionId)
        {
            var client = GetAuthenticatedClient();
            var response = await client.PostAsync($"/api/team/{teamId}/leave", null);
            if (response.IsSuccessStatusCode)
            {
                TempData["GlobalSuccess"] = "Rời đội thành công.";
                return RedirectToPage("/V2/Competitions/Detail", new { id = competitionId });
            }
            
            
            await HandleErrorResponseAsync(response);
            return RedirectToPage(new { id = teamId });
        }

        public async Task<IActionResult> OnPostMakeLeaderAsync([FromForm] Guid teamId, [FromForm] Guid newUserId)
        {
            var client = GetAuthenticatedClient();
            var response = await client.PutAsJsonAsync($"/api/team/{teamId}/transfer-leader/{newUserId}", new { newUserId });
            if (!response.IsSuccessStatusCode)
                await HandleErrorResponseAsync(response);
            else
                TempData["GlobalSuccess"] = "Chuyển quyền trưởng đội thành công.";
            return RedirectToPage(new { id = teamId });
        }

        public async Task<IActionResult> OnPostRemoveMemberAsync([FromForm] Guid teamId, [FromForm] Guid userId)
        {
            var client = GetAuthenticatedClient();
            var response = await client.DeleteAsync($"/api/team/{teamId}/members/{userId}");
            if (!response.IsSuccessStatusCode)
                await HandleErrorResponseAsync(response);
            else
                TempData["GlobalSuccess"] = "Xóa thành viên thành công.";
            return RedirectToPage(new { id = teamId });
        }

        public async Task<IActionResult> OnPostEditTeamAsync([FromForm] Guid teamId, [FromForm] string teamName, [FromForm] string? description)
        {
            var client = GetAuthenticatedClient();
            var response = await client.PutAsJsonAsync($"/api/team/{teamId}", new { teamName, description });
            if (!response.IsSuccessStatusCode)
                await HandleErrorResponseAsync(response);
            else
                TempData["GlobalSuccess"] = "Cập nhật thông tin đội thành công.";
            return RedirectToPage(new { id = teamId });
        }

        // --- Proxy JS API Handlers ---
        public async Task<IActionResult> OnGetSearchPlayersAsync(Guid competitionId, string q)
        {
            var client = GetAuthenticatedClient();
            var response = await client.GetAsync($"/api/user/search?competitionId={competitionId}&q={Uri.EscapeDataString(q)}");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return Content(content, "application/json");
            }
            return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        public async Task<IActionResult> OnPostInviteUserAsync(Guid id, [FromForm] Guid userId, [FromForm] bool force)
        {
            var client = GetAuthenticatedClient();
            var req = new { userId = userId, force = force };
            var response = await client.PostAsJsonAsync($"/api/team/{id}/invite", req);
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return Content(content, "application/json"); 
            }
            return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        public async Task<IActionResult> OnPostRemoveMemberXHRAsync([FromForm] Guid teamId, [FromForm] Guid userId)
        {
            var client = GetAuthenticatedClient();
            var response = await client.DeleteAsync($"/api/team/{teamId}/members/{userId}");
            if (response.IsSuccessStatusCode)
            {
                return new JsonResult(new { success = true });
            }
            return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }
    }
}
