using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Competitions;

public class AppealModel : PageModel
{
    private readonly IAppealApiClient _appealApiClient;
    private readonly ICompetitionApiClient _competitionApiClient;
    public AppealModel(IAppealApiClient appealApiClient, ICompetitionApiClient competitionApiClient)
    {
        _appealApiClient = appealApiClient;
        _competitionApiClient = competitionApiClient;
    }

    [BindProperty(SupportsGet = true)]
    public Guid CompetitionId { get; set; }

    [BindProperty]
    public string? CompetitionTitle { get; set; }

    [BindProperty]
    public decimal? OfficialScore { get; set; }

    public int? RankNumber { get; set; }

 
    public decimal? DisplayScore { get; set; }

    [BindProperty]
    public DateTime? AppealCloseAt { get; set; }

    [BindProperty]
    public CreateAppealCaseRequest Input { get; set; } = new();

    public List<AppealCaseResponseVm> Appeals { get; set; } = new();

    [TempData]
    public string? SuccessMessage { get; set; }

    public string? ErrorMessage { get; set; }


    public string AppealDeadlineText
    {
        get
        {
            if (!AppealCloseAt.HasValue)
                return "Hạn chót được kiểm tra trên máy chủ khi gửi.";

            var remaining = AppealCloseAt.Value - DateTime.UtcNow;

            if (remaining.TotalSeconds <= 0)
                return "Màn hình khiếu nại đã đóng";

            if (remaining.TotalDays >= 1)
                return $"Appeal closes in {(int)Math.Ceiling(remaining.TotalDays)} day(s)";

            if (remaining.TotalHours >= 1)
                return $"Appeal closes in {(int)Math.Ceiling(remaining.TotalHours)} hour(s)";

            return $"Appeal closes in {(int)Math.Ceiling(remaining.TotalMinutes)} minute(s)";
        }
    }

    public async Task<IActionResult> OnGetAsync(Guid? competitionId)
    {
        if (competitionId.HasValue && competitionId.Value != Guid.Empty)
        {
            CompetitionId = competitionId.Value;
            Input.CompetitionId = competitionId.Value;
        }

        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
        {
            return RedirectToPage("/Auth/Login");
        }

        if (CompetitionId != Guid.Empty)
        {
            await LoadCompetitionInfoAsync(token);
            await LoadAppealsAsync(token);
            ComputeDisplayScore();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid competitionId)
    {
        CompetitionId = competitionId;
        Input.CompetitionId = competitionId;

        var token = GetAccessToken();
        if (string.IsNullOrWhiteSpace(token))
        {
            return RedirectToPage("/Auth/Login");
        }

        if (!ModelState.IsValid)
        {
            await LoadCompetitionInfoAsync(token);
            await LoadAppealsAsync(token);
            ComputeDisplayScore();
            return Page();
        }

        try
        {
            await _appealApiClient.CreateAppealAsync(Input, token);
            SuccessMessage = "Đã gửi khiếu nại thành công.";

            return RedirectToPage(new
            {
                competitionId = CompetitionId
            });
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            await LoadCompetitionInfoAsync(token);
            await LoadAppealsAsync(token);
            ComputeDisplayScore();
            return Page();
        }
    }

    private async Task LoadCompetitionInfoAsync(string token)
    {
        try
        {
            var detail = await _competitionApiClient.GetAuthCompetitionDetailAsync(token, CompetitionId);
            if (detail != null)
            {
                CompetitionTitle = detail.Title;
                AppealCloseAt = detail.AppealCloseAt;

                if (detail.IsResultsPublished && detail.Results.Count > 0)
                {
                    var currentUserId = GetCurrentUserId(token);

                   
                    foreach (var result in detail.Results)
                    {
                        if (detail.IsUserRegistered || detail.UserTeamId.HasValue)
                        {
                            if ((detail.ParticipationModeCode == "TEAM" && detail.UserTeamId.HasValue
                                && result.OwnerTypeCode == "TEAM" && result.OwnerDisplayName == detail.UserTeamName)
                                || (detail.ParticipationModeCode != "TEAM" && detail.IsUserRegistered))
                            {
                                OfficialScore = result.FinalScore;
                                RankNumber = (int?)result.Rank;
                                break;
                            }
                        }
                    }
                }
            }
        }
        catch
        {
        }
    }

    private async Task LoadAppealsAsync(string token)
    {
        Appeals = await _appealApiClient.GetMyAppealsAsync(CompetitionId, token);
    }

    private void ComputeDisplayScore()
    {
        var latestAppeal = Appeals.OrderByDescending(a => a.SubmittedAt).FirstOrDefault();

        if (latestAppeal != null && latestAppeal.StatusCode?.ToUpperInvariant() == "PROCESSING")
        {
            DisplayScore = latestAppeal.OldFinalScore;
            RankNumber = latestAppeal.OldRankNumber;
        }
        else
        {
           
            DisplayScore = OfficialScore;
        }
    }

    private Guid GetCurrentUserId(string token)
    {
        try
        {
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);
            var claim = jwtToken.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)
                     ?? jwtToken.Claims.FirstOrDefault(c => c.Type == "nameid")
                     ?? jwtToken.Claims.FirstOrDefault(c => c.Type == "id");
            if (claim != null && Guid.TryParse(claim.Value, out var userId))
            {
                return userId;
            }
        }
        catch { }
        return Guid.Empty;
    }

    private string? GetAccessToken()
    {
        return Request.Cookies["access_token"]
               ?? Request.Cookies["AccessToken"]
               ?? Request.Cookies["jwt"];
    }

    public string GetStatusText(string statusCode)
    {
        return statusCode?.ToUpperInvariant() switch
        {
            "PROCESSING" => "Đang Xử Lý",
            "PROCESSED" => "Đã Xử Lý",
            "REJECTED" => "Từ Chối",
            _ => statusCode ?? "Không rõ"
        };
    }

    public string GetBadgeClass(string statusCode)
    {
        return statusCode?.ToUpperInvariant() switch
        {
            "PROCESSING" => "bg-primary bg-opacity-10 text-primary border border-primary border-opacity-25",
            "PROCESSED" => "bg-success bg-opacity-10 text-success border border-success border-opacity-25",
            "REJECTED" => "bg-danger bg-opacity-10 text-danger border border-danger border-opacity-25",
            _ => "bg-secondary bg-opacity-10 text-secondary border border-secondary border-opacity-25"
        };
    }

    public string GetTimelineClass(string statusCode)
    {
        return statusCode?.ToUpperInvariant() switch
        {
            "PROCESSED" => "resolved",
            "REJECTED" => "rejected",
            _ => string.Empty
        };
    }

    public string GetRelativeTime(DateTime dateTime)
    {
        var span = DateTime.UtcNow - dateTime;

        if (span.TotalMinutes < 1) return "vừa xong";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} phút trước";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} giờ trước";
        if (span.TotalDays < 30) return $"{(int)span.TotalDays} ngày trước";

        return Utilities.TimeZoneDateTimeHelper.Format(dateTime, null, "dd/MM/yyyy HH:mm");
    }
}