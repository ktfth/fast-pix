using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Net.Http.Json;
using Blazored.LocalStorage;
using FastPixBff.Web.Auth;
using FastPixBff.Web.Components;
using FastPixBff.Web.Models;
using FastPixBff.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Fluent UI
builder.Services.AddFluentUIComponents();

// Blazored LocalStorage
builder.Services.AddBlazoredLocalStorage();

// Auth
builder.Services.AddScoped<TokenStorageService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.Name = "FastPixAuth";
        options.Cookie.Path = "/";
        options.Events.OnRedirectToLogin = context =>
        {
            // Evita redirect loops em Blazor Server
            if (context.Request.Path.StartsWithSegments("/login"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            }
            else if (context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Redirect(context.RedirectUri);
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            }
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Redirect(context.RedirectUri);
            }
            else
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
            }
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// API Client
builder.Services.AddTransient<AuthorizedHandler>();
builder.Services.AddHttpClient<FastPixApiClient>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5180";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
}).AddHttpMessageHandler<AuthorizedHandler>();

// Blazor
builder.Services.AddHttpContextAccessor();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePages(async context =>
{
    if (context.HttpContext.Response.StatusCode == StatusCodes.Status404NotFound)
    {
        context.HttpContext.Response.Redirect("/not-found");
    }
});
app.UseHttpsRedirection();

app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/auth/login", async (
    HttpContext context,
    IConfiguration configuration,
    [FromForm] string clientId,
    [FromForm] string clientSecret,
    [FromForm] string? returnUrl,
    CancellationToken ct) =>
{
    var baseUrl = configuration["Api:BaseUrl"] ?? "http://localhost:5180";
    using var http = new HttpClient { BaseAddress = new Uri(baseUrl) };

    var response = await http.PostAsJsonAsync("/auth/token", new
    {
        clientId,
        clientSecret
    }, ct);

    if (!response.IsSuccessStatusCode)
    {
        // Redireciona de volta para login com erro
        return Results.Redirect($"/login?error=invalid_credentials&returnUrl={Uri.EscapeDataString(returnUrl ?? "/")}");
    }

    var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct);
    if (tokenResponse is null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
    {
        return Results.Redirect($"/login?error=server_error&returnUrl={Uri.EscapeDataString(returnUrl ?? "/")}");
    }

    var handler = new JwtSecurityTokenHandler();
    var token = handler.ReadJwtToken(tokenResponse.AccessToken);
    var identity = new ClaimsIdentity(token.Claims, CookieAuthenticationDefaults.AuthenticationScheme);
    var principal = new ClaimsPrincipal(identity);

    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        principal,
        new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(tokenResponse.ExpiresIn),
            AllowRefresh = true
        });

    // Redireciona para página intermediária que salva o token e depois redireciona
    var redirectTarget = string.IsNullOrWhiteSpace(returnUrl) ? "/" : returnUrl;
    return Results.Content($@"
<!DOCTYPE html>
<html>
<head>
    <title>Autenticando...</title>
</head>
<body>
    <p>Autenticando...</p>
    <script>
        localStorage.setItem('authToken', '{tokenResponse.AccessToken}');
        localStorage.setItem('authExpiresAt', '{DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn - 60):o}');
        window.location.href = '{redirectTarget}';
    </script>
</body>
</html>
", "text/html");
}).AllowAnonymous().DisableAntiforgery();

app.MapPost("/auth/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Ok(new { success = true });
}).RequireAuthorization();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

public sealed record LoginRequest(string ClientId, string ClientSecret);
