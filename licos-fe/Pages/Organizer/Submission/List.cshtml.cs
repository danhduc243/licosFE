using licos_fe.Auth;
using licos_fe.DTOs.Score;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;

namespace licos_fe.Pages.Organizer.Submission
{
    public class ListModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, ILogger<ListModel> logger) : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<ListModel> _logger = logger;

        [TempData]
        public string? SuccessMessage { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public List<SubmissionListDto> Submissions { get; set; } = new();
        public string ParticipationMode { get; set; } = "TEAM";
        public string EvaluationMode { get; set; } = "ORGANIZER_ONLY";
        public Guid CompetitionId { get; set; }
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool IsCompetitionOwner { get; set; }
        public async Task<IActionResult> OnGetAsync(Guid competitionId, int page = 1, int pageSize = 10)
        {
            CompetitionId = competitionId;
            CurrentPage = page;
            PageSize = pageSize;
            var client = GetAuthenticatedClient();

            try
            {
                var res = await client.GetAsync($"/api/Submission/competition/{competitionId}?page={page}&pageSize={pageSize}");

                if (res.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = await res.Content.ReadAsStringAsync();
                    return Page();
                }

                Submissions = await res.Content.ReadFromJsonAsync<List<SubmissionListDto>>() ?? new();

                ParticipationMode = Submissions.FirstOrDefault()?.ParticipationMode ?? "TEAM";
                EvaluationMode = Submissions.FirstOrDefault()?.EvaluationMode ?? "ORGANIZER_ONLY";
                IsCompetitionOwner = Submissions.FirstOrDefault()?.IsCompetitionOwner ?? false;
                if (res.Headers.Contains("X-Total-Count"))
                {
                    TotalCount = int.Parse(res.Headers.GetValues("X-Total-Count").First());
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tải danh sách gửi không thành công");
                TempData["ErrorMessage"] = "Không thể tải danh sách gửi.";
            }

            return Page();
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        private RedirectResult RedirectToLogin()
        {
            var returnUrl = $"{Request.Path}{Request.QueryString}";
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }
    }
}
