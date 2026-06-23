using System.Text.Json;
using System.Net.Http.Headers;
using licos_fe.Auth;
using licos_fe.Competitions.Models;
using licos_fe.Competitions.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace licos_fe.Pages.Competitions;

    public sealed class PrizeManagementModel(
        ICompetitionApiClient competitionApiClient,
        IHttpClientFactory httpClientFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<PrizeManagementModel> logger) : PageModel
    {
        private const string RoleOrganizer = "ORGANIZER";
        private readonly ICompetitionApiClient _competitionApiClient = competitionApiClient;
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
        private readonly ILogger<PrizeManagementModel> _logger = logger;

        public CompetitionResponseDto? Competition { get; private set; }
        public bool IsLocked { get; private set; }

        public List<PrizeDto> Prizes { get; set; } = [];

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

        public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken cancellationToken)
        {
            var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
            var guard = EnsureOrganizerAccess(accessToken);
            if (guard is not null) return guard;

            var competition = await _competitionApiClient.GetByIdAsync(accessToken!, id, cancellationToken);
            if (competition is null) return NotFound();

            Competition = competition;
            
            // Logic khóa: Mở nếu ở DRAFT/PENDING_MENTOR_REVIEW hoặc REGISTRATION_OPEN mà chưa đến giờ mở.
            bool canEdit = (competition.StatusCode == "DRAFT" || competition.StatusCode == "PENDING_MENTOR_REVIEW") || 
                           (competition.StatusCode == "REGISTRATION_OPEN" && DateTime.UtcNow < competition.RegistrationOpenAt);
            IsLocked = !canEdit;

            // Load prizes from BE via raw HttpClient proxy pattern
            var client = GetAuthenticatedClient();
            var response = await client.GetAsync($"/api/Prize/competition/{id}", cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                var payload = await response.Content.ReadFromJsonAsync<BaseResponse<IEnumerable<PrizeDto>>>(cancellationToken: cancellationToken);
                if (payload?.Data != null)
                {
                    Prizes = payload.Data.ToList();
                }
            }

            return Page();
        }

        /*
         * AJAX handler to fetch certificate templates for this organizer
         */
        public async Task<IActionResult> OnGetCertificateTemplatesAsync(CancellationToken cancellationToken)
        {
            var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
            var guard = EnsureOrganizerAccess(accessToken);
            if (guard is not null) return new UnauthorizedObjectResult(new { message = "Unauthorized" });

            try
            {
                var client = GetAuthenticatedClient();
                var response = await client.GetAsync("/api/certificates/templates", cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync(cancellationToken);
                    return new ContentResult
                    {
                        Content = json,
                        ContentType = "application/json",
                        StatusCode = 200
                    };
                }

                return StatusCode((int)response.StatusCode, new { message = "Failed to fetch certificate templates" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching certificate templates");
                return StatusCode(500, new { message = "Unexpected error fetching certificate templates" });
            }
        }

        /*
         * AJAX handler to save all prizes (Proxy endpoint)
         */
        public async Task<IActionResult> OnPostSavePrizesAsync(Guid id, [FromBody] SavePrizesRequest request, CancellationToken cancellationToken)
        {
            var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
            var guard = EnsureOrganizerAccess(accessToken);
            if (guard is not null) return new UnauthorizedObjectResult(new { message = "Unauthorized" });

            var competition = await _competitionApiClient.GetByIdAsync(accessToken!, id, cancellationToken);
            if (competition is null) return NotFound(new { message = "Competition not found" });

            bool canEdit = (competition.StatusCode == "DRAFT" || competition.StatusCode == "PENDING_MENTOR_REVIEW") || 
                           (competition.StatusCode == "REGISTRATION_OPEN" && DateTime.UtcNow < competition.RegistrationOpenAt);
            
            if (!canEdit)
            {
                return new BadRequestObjectResult(new { message = "Cấu hình giải thưởng đã bị khóa cho cuộc thi này." });
            }

            try
            {
                var client = GetAuthenticatedClient();
                
                // Fetch existing prizes to determine deletions
                List<PrizeDto> existingPrizes = new List<PrizeDto>();
                var getPrizesRes = await client.GetAsync($"/api/Prize/competition/{id}", cancellationToken);
                if (getPrizesRes.IsSuccessStatusCode)
                {
                    var payload = await getPrizesRes.Content.ReadFromJsonAsync<BaseResponse<IEnumerable<PrizeDto>>>(cancellationToken: cancellationToken);
                    if (payload?.Data != null) existingPrizes = payload.Data.ToList();
                }

                var incomingIds = request.Prizes.Where(p => p.PrizeId.HasValue).Select(p => p.PrizeId!.Value).ToList();

                // 1. Delete removed prizes
                var prizesToDelete = existingPrizes.Where(ep => !incomingIds.Contains(ep.PrizeId)).ToList();
                foreach (var p in prizesToDelete)
                {
                    await client.DeleteAsync($"/api/Prize/{p.PrizeId}", cancellationToken);
                }

                // 2. Add or Update
                foreach (var p in request.Prizes)
                {
                    if (p.PrizeId.HasValue && existingPrizes.Any(ep => ep.PrizeId == p.PrizeId.Value))
                    {
                        // Update
                        var updateDto = new UpdatePrizeDto
                        {
                            PrizeName = p.PrizeName,
                            PrizeDescription = p.PrizeDescription,
                            MonetaryValue = p.MonetaryValue,
                            CertificateTemplateId = p.CertificateTemplateId,
                            RankFrom = p.RankFrom,
                            RankTo = p.RankTo,
                            Rewards = p.Rewards.Select(r => new CreatePrizeRewardDto
                            {
                                RewardName = r.RewardName,
                                Description = r.Description,
                                ImageId = r.ImageId,
                                Value = r.Value
                            }).ToList()
                        };
                        var res = await client.PutAsJsonAsync($"/api/Prize/{p.PrizeId.Value}", updateDto, cancellationToken);
                        if (!res.IsSuccessStatusCode)
                        {
                            var error = await res.Content.ReadFromJsonAsync<BaseResponse<object>>(cancellationToken: cancellationToken);
                            return new BadRequestObjectResult(new { message = error?.Message ?? "Failed to update prize" });
                        }
                    }
                    else
                    {
                        // Add
                        var addDto = new CreatePrizeDto
                        {
                            CompetitionId = id,
                            PrizeName = p.PrizeName,
                            PrizeDescription = p.PrizeDescription,
                            MonetaryValue = p.MonetaryValue,
                            CertificateTemplateId = p.CertificateTemplateId,
                            RankFrom = p.RankFrom,
                            RankTo = p.RankTo,
                            Rewards = p.Rewards.Select(r => new CreatePrizeRewardDto
                            {
                                RewardName = r.RewardName,
                                Description = r.Description,
                                ImageId = r.ImageId,
                                Value = r.Value
                            }).ToList()
                        };
                        var res = await client.PostAsJsonAsync($"/api/Prize", addDto, cancellationToken);
                        if (!res.IsSuccessStatusCode)
                        {
                            var error = await res.Content.ReadFromJsonAsync<BaseResponse<object>>(cancellationToken: cancellationToken);
                            return new BadRequestObjectResult(new { message = error?.Message ?? "Failed to add prize" });
                        }
                    }
                }

                TempData["GlobalSuccess"] = "Lưu giải thưởng thành công!";
                return new JsonResult(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error saving prizes for CompetitionId={CompetitionId}", id);
                return StatusCode(500, new { message = "Unexpected error while saving prizes." });
            }
        }

    /*
     * AJAX handler to upload a single reward image to Cloudinary via backend MediaController
     */
    public async Task<IActionResult> OnPostUploadRewardImageAsync(Guid id, IFormFile image, CancellationToken cancellationToken)
    {
        var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
        var guard = EnsureOrganizerAccess(accessToken);
        if (guard is not null) return new UnauthorizedObjectResult(new { message = "Unauthorized" });

        if (image == null || image.Length == 0)
            return BadRequest("No file uploaded.");

        var competition = await _competitionApiClient.GetByIdAsync(accessToken!, id, cancellationToken);
        if (competition is null) return NotFound(new { message = "Competition not found" });

        try
        {
            var client = GetAuthenticatedClient();
            using var content = new MultipartFormDataContent();
            using var fileStream = image.OpenReadStream();
            using var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(image.ContentType);
            content.Add(streamContent, "file", image.FileName);

            var response = await client.PostAsync($"/api/Competition/{id}/media?type=REWARD_IMAGE", content, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<CompetitionMediaDto>(cancellationToken: cancellationToken);
                return new JsonResult(result);
            }

            var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            return StatusCode((int)response.StatusCode, new { message = "Failed to upload image", details = errorResponse });

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error uploading reward image for CompetitionId={CompetitionId}", id);
            return StatusCode(500, new { message = "Unexpected error while uploading image." });
        }
    }

        /*
         * AJAX handler to upload MULTIPLE reward images to Cloudinary via backend MediaController
         */
        public async Task<IActionResult> OnPostBatchUploadRewardImagesAsync(Guid id, [FromForm] IEnumerable<IFormFile> images, CancellationToken cancellationToken)
        {
            var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
            var guard = EnsureOrganizerAccess(accessToken);
            if (guard is not null) return new UnauthorizedObjectResult(new { message = "Unauthorized" });

            if (images == null || !images.Any())
                return BadRequest("No files uploaded.");

            var competition = await _competitionApiClient.GetByIdAsync(accessToken!, id, cancellationToken);
            if (competition is null) return NotFound(new { message = "Competition not found" });

            try
            {
                var client = GetAuthenticatedClient();
                using var content = new MultipartFormDataContent();
                
                foreach (var image in images)
                {
                    var fileStream = image.OpenReadStream();
                    var streamContent = new StreamContent(fileStream);
                    streamContent.Headers.ContentType = new MediaTypeHeaderValue(image.ContentType);
                    content.Add(streamContent, "files", image.FileName);
                }

                var response = await client.PostAsync($"/api/Competition/{id}/media/batch?type=REWARD_IMAGE", content, cancellationToken);
                
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<IEnumerable<CompetitionMediaDto>>(cancellationToken: cancellationToken);
                    return new JsonResult(result);
                }
                
                var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning("Batch upload reward images failed for CompetitionId={CompetitionId}. StatusCode={StatusCode}, Error={Error}",
                                id, response.StatusCode, errorResponse);
            return StatusCode((int)response.StatusCode, new { message = "Không thể tải lên danh sách ảnh phần thưởng.", details = errorResponse });
        }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error batch uploading reward images for CompetitionId={CompetitionId}", id);
                return StatusCode(500, new { message = "Unexpected error while uploading images." });
            }
        }

        /*
         * AJAX handler to delete a single reward image from Cloudinary via backend MediaController
         */
        public async Task<IActionResult> OnPostDeleteRewardImageAsync(Guid id, [FromBody] DeleteRewardImageRequest req, CancellationToken cancellationToken)
        {
            var accessToken = AccessTokenCookieHelper.GetValidAccessToken(HttpContext);
            var guard = EnsureOrganizerAccess(accessToken);
            if (guard is not null) return new UnauthorizedObjectResult(new { message = "Unauthorized" });

            if (req.MediaId == Guid.Empty)
                return BadRequest("Invalid media ID.");

            try
            {
                var client = GetAuthenticatedClient();
                var response = await client.DeleteAsync($"/api/Competition/{id}/media/{req.MediaId}", cancellationToken);
                
                if (response.IsSuccessStatusCode)
                {
                    return new JsonResult(new { success = true });
                }
                
                var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
                return StatusCode((int)response.StatusCode, new { message = "Failed to delete image", details = errorResponse });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error deleting reward image {MediaId} for CompetitionId={CompetitionId}", req.MediaId, id);
                return StatusCode(500, new { message = "Unexpected error while deleting image." });
            }
        }

        private IActionResult? EnsureOrganizerAccess(string? accessToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return RedirectToLogin();
            }
            if (!UserRoleHelper.HasRole(HttpContext, RoleOrganizer))
            {
                return RedirectToPage("/Competitions/Browse");
            }
            return null;
        }

        private RedirectResult RedirectToLogin()
        {
            var returnUrl = $"{Request.Path}{Request.QueryString}";
            return Redirect($"/Auth/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }
    }

public class SavePrizesRequest
{
    public List<SavePrizeItem> Prizes { get; set; } = [];
}

public class SavePrizeItem
{
    public Guid? PrizeId { get; set; }
    public string PrizeName { get; set; } = string.Empty;
    public string? PrizeDescription { get; set; }
    public decimal? MonetaryValue { get; set; }
    public Guid? CertificateTemplateId { get; set; }
    public int? RankFrom { get; set; }
    public int? RankTo { get; set; }
    public List<SavePrizeRewardItem> Rewards { get; set; } = [];
}

public class SavePrizeRewardItem
{
    public string RewardName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? ImageId { get; set; }
    public decimal Value { get; set; }
}

public class DeleteRewardImageRequest
{
    public Guid MediaId { get; set; }
}
