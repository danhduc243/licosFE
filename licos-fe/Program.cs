using licos_fe.Competitions.Services;
using licos_fe.Filters;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddPageRoute("/Auth/Login", "");

    // Phân quyền cho các thư mục cụ thể
    options.Conventions.AddFolderApplicationModelConvention("/Organizer", model =>
        model.Filters.Add(new AuthorizeFolderFilter(new[] { "ORGANIZER", "MENTOR", "ADMIN" })));

    options.Conventions.AddFolderApplicationModelConvention("/Admin", model =>
        model.Filters.Add(new AuthorizeFolderFilter(new[] { "ADMIN" })));

    options.Conventions.AddFolderApplicationModelConvention("/Member", model =>
        model.Filters.Add(new AuthorizeFolderFilter()));

    options.Conventions.AddFolderApplicationModelConvention("/Profile", model =>
        model.Filters.Add(new AuthorizeFolderFilter()));

    options.Conventions.AddFolderApplicationModelConvention("/Notifications", model =>
        model.Filters.Add(new AuthorizeFolderFilter()));

    options.Conventions.AddFolderApplicationModelConvention("/TeamManagement", model =>
        model.Filters.Add(new AuthorizeFolderFilter()));
})
.AddMvcOptions(options =>
{
    options.Filters.Add<licos_fe.Filters.GlobalExceptionFilter>();
});
var backendBaseUrl =
    builder.Configuration["Api:BaseUrl"]
    ?? builder.Configuration["BackendApiUrl"]
    ?? Environment.GetEnvironmentVariable("Api__BaseUrl")
    ?? Environment.GetEnvironmentVariable("BackendApiUrl")
    ?? "https://localhost:7097";

if (!Uri.TryCreate(backendBaseUrl, UriKind.Absolute, out var backendBaseUri))
{
    throw new InvalidOperationException(
        $"Invalid backend API base URL '{backendBaseUrl}'. " +
        "Please set Api:BaseUrl (or BackendApiUrl) to a valid absolute URL.");
}

builder.Services.AddHttpClient("BackendAPI", client =>
{
    client.BaseAddress = backendBaseUri;
});

builder.Services.AddHttpClient("BE", client =>
{
    client.BaseAddress = backendBaseUri;
});

builder.Services.AddHttpClient<ICompetitionApiClient, CompetitionApiClient>(client =>
{
    client.BaseAddress = backendBaseUri;
});

builder.Services.AddHttpClient<IAppealApiClient, AppealApiClient>(client =>
{
    client.BaseAddress = backendBaseUri;
});

builder.Services.AddHttpClient<IPublicPostApiClient, PublicPostApiClient>(client =>
{
    client.BaseAddress = backendBaseUri;
});

builder.Services.AddHttpClient<IProfileApiClient, ProfileApiClient>(client =>
{
    client.BaseAddress = backendBaseUri;
});

// Nếu bạn dùng helper BeApiClient ở bước trước:
builder.Services.AddHttpContextAccessor();
// builder.Services.AddScoped<BeApiClient>(); // bật nếu bạn đã tạo class này

var app = builder.Build();

app.Logger.LogInformation("Resolved backend API base URL: {BackendBaseUrl}", backendBaseUri);

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseStatusCodePagesWithReExecute("/Errors/404");

app.UseRouting();

// FE Razor Pages không cần UseAuthorization (trừ khi bạn triển khai auth middleware riêng)
// app.UseAuthorization();

app.MapRazorPages();
app.Run();
