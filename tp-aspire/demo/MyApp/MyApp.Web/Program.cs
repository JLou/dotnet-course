using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.IdentityModel.Tokens;
using MyApp.Contracts;
using MyApp.Web;
using MyApp.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddRazorComponents();
builder.Services.AddScoped<IValidator<CreateTodoRequest>, CreateTodoValidator>();
builder.Services.AddHttpClient<TodoClient>(client =>
    client.BaseAddress = new Uri("https+http://apiservice"));

builder.Services.AddHttpContextAccessor();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("TodoUser", policy => policy.RequireAuthenticatedUser().RequireRole("user"))
    .AddPolicy("TodoAdmin", policy => policy.RequireAuthenticatedUser().RequireRole("admin"));

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = "oidc";
})
.AddCookie(options =>
{
    options.SlidingExpiration = false;
    options.AccessDeniedPath = "/access-denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
})
.AddOpenIdConnect("oidc", options =>
{
    options.Authority = builder.Configuration["Authentication:Authority"]
        ?? throw new InvalidOperationException("Authority absente.");
    options.ClientId = builder.Configuration["Authentication:ClientId"]
        ?? throw new InvalidOperationException("ClientId absent.");
    options.ClientSecret = builder.Configuration["Authentication:ClientSecret"]
        ?? throw new InvalidOperationException("ClientSecret absent.");
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.ResponseType = "code";
    options.UsePkce = true;
    options.SaveTokens = true;
    options.MapInboundClaims = false;
    options.CallbackPath = "/signin-oidc";
    options.SignedOutCallbackPath = "/signout-callback-oidc";
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("todo-api");
    options.TokenValidationParameters = new TokenValidationParameters
    {
        NameClaimType = "preferred_username",
        RoleClaimType = "role"
    };
    options.Events.OnTicketReceived = context =>
    {
        var properties = context.Properties
            ?? throw new InvalidOperationException("Ticket d'authentification absent.");
        var expiration = properties.GetTokenValue("expires_at");
        if (!DateTimeOffset.TryParse(expiration, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var expiresAt))
            throw new InvalidOperationException("Expiration du jeton absente ou invalide.");

        properties.ExpiresUtc = expiresAt;
        properties.AllowRefresh = false;
        return Task.CompletedTask;
    };
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapGet("/login", () => Results.Challenge(
    new AuthenticationProperties { RedirectUri = "/todos/create" },
    ["oidc"])).AllowAnonymous();
app.MapRazorComponents<App>();
app.MapDefaultEndpoints();
app.Run();
