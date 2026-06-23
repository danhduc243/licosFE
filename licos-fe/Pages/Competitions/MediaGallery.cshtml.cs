using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace licos_fe.Pages.Competitions
{
    public class MediaGalleryModel : PageModel
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _config;

        public MediaGalleryModel(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
            _config = config;
        }

        public Guid CompetitionId { get; set; }
        public List<MediaItemDto> MediaItems { get; set; } = new();
        public string SortOrder { get; set; } = "desc";

        public async Task<IActionResult> OnGetAsync(Guid? id, string? order)
        {
            if (!id.HasValue)
            {
                return RedirectToPage("/Homes");
            }

            CompetitionId = id.Value;
            if (!string.IsNullOrEmpty(order))
            {
                SortOrder = order.ToLower() == "asc" ? "asc" : "desc";
            }

            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
            
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            try
            {
                var response = await client.GetAsync($"/api/Competition/{CompetitionId}/media");
                if (response.IsSuccessStatusCode)
                {
                    var items = await response.Content.ReadFromJsonAsync<List<MediaItemDto>>();
                    if (items != null)
                    {
                        MediaItems = items;
                    }
                }
            }
            catch (Exception ex)
            {
                // Simple fault tolerance for presentation
            }

            return Page();
        }

        public async Task<IActionResult> OnPostUploadImagesAsync(Guid id, [FromForm] IFormFileCollection files)
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];
            
            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var content = new MultipartFormDataContent();
            foreach (var file in files)
            {
                var fileContent = new StreamContent(file.OpenReadStream());
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                content.Add(fileContent, "files", file.FileName);
            }

            var response = await client.PostAsync($"/api/Competition/{id}/media/batch", content);
            if (response.IsSuccessStatusCode)
            {
                return new JsonResult(await response.Content.ReadFromJsonAsync<IEnumerable<MediaItemDto>>());
            }

            return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        public async Task<IActionResult> OnPostUploadVideoBatchAsync(Guid id, [FromBody] VideoBatchUploadRequest request)
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];

            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var payload = new { YoutubeUrls = request.YoutubeUrls };
            var response = await client.PostAsJsonAsync($"/api/Competition/{id}/media/video/batch", payload);
            
            if (response.IsSuccessStatusCode)
            {
                return new JsonResult(await response.Content.ReadFromJsonAsync<IEnumerable<MediaItemDto>>());
            }

            return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        public async Task<IActionResult> OnPostDeleteMediaBatchAsync(Guid id, [FromBody] DeleteBatchRequest request)
        {
            var client = _httpClientFactory.CreateClient("BackendAPI");
            var token = _httpContextAccessor.HttpContext?.Request.Cookies["access_token"];


            if (!string.IsNullOrEmpty(token))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Send Delete request with a Body (which HttpClient supports via SendAsync)
            var httpRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/Competition/{id}/media/batch")
            {
                Content = JsonContent.Create(request.MediaIds)
            };

            var response = await client.SendAsync(httpRequest);
            
            if (response.IsSuccessStatusCode)
            {
                return new OkResult();
            }

            return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        }
    }

    public class VideoBatchUploadRequest
    {
        public List<string> YoutubeUrls { get; set; } = new();
    }

    public class DeleteBatchRequest
    {
        public List<Guid> MediaIds { get; set; } = new();
    }

    public class MediaItemDto
    {
        public Guid MediaId { get; set; }
        public string Url { get; set; } = string.Empty;
        public string ThumbnailUrl { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
    }
}
