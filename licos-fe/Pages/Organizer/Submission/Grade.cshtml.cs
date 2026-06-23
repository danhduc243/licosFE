using licos_fe.Auth;
using licos_fe.DTOs.Score;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace licos_fe.Pages.Organizer.Submission
{
    public class GradeModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<GradeModel> _logger;

        public GradeModel(IHttpClientFactory httpClientFactory, ILogger<GradeModel> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [BindProperty(SupportsGet = true)]
        public Guid SubmissionId { get; set; }

        [BindProperty]
        public List<CriterionScoreDto> InputScores { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public Guid CompetitionId { get; set; }

        [BindProperty]
        public bool IsGraded { get; set; }

        [BindProperty(SupportsGet = true)]
        public Guid? AppealCaseId { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? ReturnUrl { get; set; }

        [BindProperty(SupportsGet = true)]
        public decimal? OriginalFinalScore { get; set; }
        [BindProperty]
        public ScoreSubmissionDetailDto? SubmissionDetail { get; set; }

        [BindProperty(SupportsGet = true)]
        public Guid CurrentJudgeId { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var client = GetAuthenticatedClient();
                var res = await client.GetAsync($"api/score/{SubmissionId}");

                if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    var errorMessage = await res.Content.ReadAsStringAsync();

                    if (errorMessage.Contains("not assigned"))
                    {
                        TempData["ErrorMessage"] = "Bạn không được chỉ định làm giám khảo cho cuộc thi này.";

                        return RedirectToPage("/Organizer/Submission/List",
                            new { competitionId = CompetitionId });
                    }

                    TempData["ErrorMessage"] = errorMessage;
                    return Page();
                }
                if (!res.IsSuccessStatusCode)
                {
                    string errorMessage = "Không thể tải bảng điểm.";

                    try
                    {
                        var error = await res.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                        if (error != null && error.ContainsKey("message"))
                        {
                            errorMessage = error["message"];
                        }
                        else
                        {
                            errorMessage = await res.Content.ReadAsStringAsync();
                        }
                    }
                    catch
                    {
                        errorMessage = await res.Content.ReadAsStringAsync();
                    }

                    TempData["ErrorMessage"] = errorMessage;

                    return Page();
                }

                var data = await res.Content.ReadFromJsonAsync<ScorePageDto>();

                if (data != null)
                {
                    InputScores = data.Scores;
                    SubmissionDetail = data.scoreSubmissionDetail;

                    IsGraded = InputScores.Any(x => x.RawScore.HasValue);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải bảng điểm");
                TempData["ErrorMessage"] = "Không thể tải bảng điểm.";
            }

            return Page();
        }

        public async Task<IActionResult> OnPostSubmitAsync()
        {
            try
            {
                var client = GetAuthenticatedClient();

                var requestDto = new ScoreRequestDto
                {
                    CompetitionId = CompetitionId,
                    ScoredVersionId = SubmissionDetail!.LatestVersionId,
                    Scores = InputScores.Select(s => new ScoringCriterionDto
                    {
                        CriterionId = s.CriterionId,
                        RawScore = s.RawScore,
                        Comment = s.Comment
                    }).ToList()
                };

                HttpResponseMessage res;
                //bool isUpdate = IsGraded;
                bool isUpdate = AppealCaseId.HasValue && AppealCaseId != Guid.Empty;

                if (isUpdate)
                {
                    // UPDATE
                    res = await client.PutAsJsonAsync($"api/score/{SubmissionId}", requestDto);
                }
                else
                {
                    // SUBMIT
                    res = await client.PostAsJsonAsync($"api/score/{SubmissionId}", requestDto);
                }

                if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    return RedirectToLogin();

                if (!res.IsSuccessStatusCode)
                {
                    string errorMessage = "Có lỗi xảy ra khi chấm điểm.";
                    try
                    {
                        var error = await res.Content.ReadFromJsonAsync<Dictionary<string, string>>();
                        if (error != null && error.ContainsKey("message"))
                        {
                            errorMessage = error["message"];
                        }
                    }
                    catch
                    {
                        errorMessage = await res.Content.ReadAsStringAsync();
                    }
                    TempData["ErrorMessage"] = errorMessage;

                    return RedirectToPage("/Organizer/Submission/List", new { competitionId = CompetitionId });
                }

                TempData["SuccessMessage"] = isUpdate ? "Cập nhật điểm thành công!" : "Chấm điểm thành công!";

                // If came from ManageAppeals, resolve the appeal and redirect back
                if (AppealCaseId.HasValue && AppealCaseId.Value != Guid.Empty)
                {
                    try
                    {
                        // Auto-resolve the appeal as APPROVED (judge has re-graded)
                        var appealClient = HttpContext.RequestServices.GetRequiredService<licos_fe.Competitions.Services.IAppealApiClient>();
                        var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
                        if (!string.IsNullOrEmpty(token))
                        {
                            var resolveReq = new licos_fe.Competitions.Models.ResolveAppealCaseRequest
                            {
                                ActionTaken = "APPROVED",
                                ResolutionSummary = "Đã cập nhật điểm số theo yêu cầu khiếu nại.",
                                OriginalFinalScore = OriginalFinalScore
                            };
                            await appealClient.ResolveAppealAsync(AppealCaseId.Value, resolveReq, token);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Không thể tự động giải quyết khiếu nại {AppealCaseId}", AppealCaseId);
                    }
                }

                // Redirect to returnUrl if provided
                if (!string.IsNullOrWhiteSpace(ReturnUrl))
                    return Redirect(ReturnUrl);

               return RedirectToPage("/Organizer/Submission/List", new { competitionId = CompetitionId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Hệ thống lỗi khi xử lý chấm điểm.";

                return RedirectToPage("/Organizer/Submission/List", new { competitionId = CompetitionId });
            }
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);

            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            return client;
        }

        private RedirectResult RedirectToLogin()
        {
            var returnUrl = $"{Request.Path}{Request.QueryString}";
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }
    }
}