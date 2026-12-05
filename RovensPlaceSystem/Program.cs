using RovensPlaceSystem.Components;
using RovensPlaceSystem.Data;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.Text.Encodings.Web;
using RovensPlaceSystem.Models;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    var developmentKeyDirectory = Path.Combine(builder.Environment.ContentRootPath, ".dev-data-protection");
    Directory.CreateDirectory(developmentKeyDirectory);
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(developmentKeyDirectory));
}

var isPreview = builder.Configuration.GetValue<bool>("PREVIEW_MODE");
if (isPreview && !string.IsNullOrWhiteSpace(builder.Configuration["DATABASE_URL"]))
    throw new InvalidOperationException("Preview must not have DATABASE_URL configured. Use the isolated preview SQLite database.");
var postgresUrl = builder.Configuration["DATABASE_URL"];
var usesPostgres = !string.IsNullOrWhiteSpace(postgresUrl);
var databaseConnection = usesPostgres
    ? PostgresConnectionString.Normalize(postgresUrl!)
    : isPreview ? "Data Source=/tmp/rovensplace-preview.db" : builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<RovensPlaceDbContext>(options =>
{
    if (usesPostgres)
        options.UseNpgsql(databaseConnection);
    else
        options.UseSqlite(databaseConnection);
});
if (usesPostgres)
    builder.Services.AddDbContext<RovensPlacePostgresMigrationsDbContext>(options => options.UseNpgsql(databaseConnection));
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<IGuestAvailabilityLookup>(serviceProvider =>
    serviceProvider.GetRequiredService<ReservationService>());
builder.Services.AddScoped<AssistantKnowledgeService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<DailyIncomeService>();
builder.Services.AddScoped<AccommodationPricingService>();
builder.Services.AddScoped<GuestFeedbackService>();
builder.Services.AddScoped<IPasswordHasher<ResortAccount>, PasswordHasher<ResortAccount>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        ConfigureSessionCookie(options, "RovensPlace.Auth");
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = async context =>
        {
            var idValue = context.Principal?.FindFirstValue("AccountId");
            var stamp = context.Principal?.FindFirstValue("SecurityStamp");
            if (!int.TryParse(idValue, out var accountId) || string.IsNullOrWhiteSpace(stamp))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var database = context.HttpContext.RequestServices.GetRequiredService<RovensPlaceDbContext>();
            var account = await database.ResortAccounts.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == accountId && item.IsActive);
            if (account is null || !string.Equals(account.SecurityStamp, stamp, StringComparison.Ordinal))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    })
    .AddCookie(GuestEmailAccessService.AuthenticationScheme, options =>
    {
        ConfigureSessionCookie(options, "RovensPlace.GuestAuth");
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = async context =>
        {
            var database = context.HttpContext.RequestServices.GetRequiredService<RovensPlaceDbContext>();
            if (context.Principal is not { } guest ||
                GuestEmailAccessService.GetGuestId(guest) is not Guid guestId ||
                !await database.GuestAccounts.AnyAsync(account => account.Id == guestId, context.HttpContext.RequestAborted))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(GuestEmailAccessService.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
        await context.HttpContext.Response.WriteAsync("Too many sign-in attempts. Please wait and try again.", cancellationToken);
    options.AddFixedWindowLimiter("guest-code-send", limiter =>
    {
        limiter.PermitLimit = 40;
        limiter.Window = TimeSpan.FromMinutes(10);
    });
    options.AddFixedWindowLimiter("guest-code-verify", limiter =>
    {
        limiter.PermitLimit = 120;
        limiter.Window = TimeSpan.FromMinutes(10);
    });
    options.AddFixedWindowLimiter("staff-recovery-send", limiter =>
    {
        limiter.PermitLimit = 30;
        limiter.Window = TimeSpan.FromMinutes(10);
    });
    options.AddFixedWindowLimiter("staff-recovery-verify", limiter =>
    {
        limiter.PermitLimit = 90;
        limiter.Window = TimeSpan.FromMinutes(10);
    });
});
builder.Services.AddHttpClient<BrevoEmailService>(client => client.Timeout = TimeSpan.FromSeconds(12));
builder.Services.AddScoped<GuestEmailAccessService>();
builder.Services.AddScoped<StaffRecoveryService>();
builder.Services.AddScoped<ApprovalEmailService>();
builder.Services.AddHostedService<ApprovalEmailWorker>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpClient<GuestInquiryService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (isPreview)
    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
        await next();
    });

await using (var scope = app.Services.CreateAsyncScope())
{
    if (usesPostgres)
    {
        var postgresDatabase = scope.ServiceProvider.GetRequiredService<RovensPlacePostgresMigrationsDbContext>();
        await postgresDatabase.Database.MigrateAsync();
    }
    else
    {
        var database = scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>();
        await database.Database.MigrateAsync();
    }
    await scope.ServiceProvider.GetRequiredService<AccountService>().EnsureInitialOwnerAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseAuthentication();
app.Use(async (context, next) =>
{
    // Include the separate guest identity in the authentication state used by the Blazor circuit.
    var guest = await context.AuthenticateAsync(GuestEmailAccessService.AuthenticationScheme);
    if (guest.Principal is { } principal)
    {
        context.User = new ClaimsPrincipal(context.User.Identities.Where(identity => identity.IsAuthenticated)
            .Concat(principal.Identities));
    }
    await next();
});
app.UseAuthorization();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();
app.UseRateLimiter();

app.MapGet("/auth/login", (HttpContext context, IAntiforgery antiforgery) =>
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    var requestToken = HtmlEncoder.Default.Encode(tokens.RequestToken ?? "");
    var hasError = context.Request.Query.ContainsKey("error");
    var errorMessage = hasError ? "The sign-in details were not recognized." : "";
    var errorMarkup = hasError ? $"<p class=\"error\" role=\"alert\">{HtmlEncoder.Default.Encode(errorMessage)}</p>" : "";
    var successMessage = context.Request.Query.ContainsKey("reset") ? "Password reset. Sign in with your new password."
        : context.Request.Query.ContainsKey("recovery") ? "Recovery email verified. Sign in again to open the reservation desk."
        : context.Request.Query.ContainsKey("updated") ? "Admin login updated. Sign in with the new credentials." : "";
    var updatedMarkup = successMessage.Length == 0 ? "" : $"<p class=\"notice\" role=\"status\">{successMessage}</p>";
    var html = $$"""
        <!doctype html>
        <html lang="en">
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Staff sign-in · Roven's Place</title><link rel="stylesheet" href="/app.css"></head>
        <body><main class="auth-page"><a class="auth-home" href="/">← Return to Roven's Place</a><section class="form-card login-card"><p class="eyebrow">AUTHORIZED RESORT PERSONNEL</p><h1>Sign in</h1><p>Staff accounts are created by the owner/admin.</p>{{updatedMarkup}}{{errorMarkup}}<form method="post" action="/auth/login"><input type="hidden" name="__RequestVerificationToken" value="{{requestToken}}"><label>Username<input name="username" autocomplete="username" required maxlength="100"></label><label>Password<div class="password-field"><input id="login-password" name="password" type="password" autocomplete="current-password" required maxlength="200"><button class="password-toggle" type="button" aria-controls="login-password" aria-label="Show password" aria-pressed="false" title="Show password" onclick="toggleLoginPassword()"><span class="password-visibility-icon" aria-hidden="true"></span></button></div></label><button class="primary-button" type="submit">Sign in</button></form><p><a href="/auth/forgot-password">Forgot password?</a></p></section></main><script>function toggleLoginPassword(){const input=document.getElementById('login-password');const button=document.querySelector('.password-toggle');const reveal=input.type==='password';input.type=reveal?'text':'password';button.setAttribute('title',reveal?'Hide password':'Show password');button.setAttribute('aria-label',reveal?'Hide password':'Show password');button.setAttribute('aria-pressed',String(reveal));}</script></body>
        </html>
        """;
    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapPost("/auth/login", async (HttpContext context, IAntiforgery antiforgery, AccountService accountService) =>
{
    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (AntiforgeryValidationException)
    {
        return Results.BadRequest("The sign-in page expired. Reload it and try again.");
    }

    var form = await context.Request.ReadFormAsync();
    var username = form["username"].ToString().Trim();
    var password = form["password"].ToString();
    if (username.Length > 100 || password.Length > 200)
        return Results.Redirect("/auth/login?error=1");
    var account = await accountService.AuthenticateAsync(username, password);
    if (account is null)
        return Results.Redirect("/auth/login?error=1");

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, account.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        new Claim(ClaimTypes.Name, account.Username),
        new Claim(ClaimTypes.Role, account.Role),
        new Claim("AccountId", account.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        new Claim("SecurityStamp", account.SecurityStamp)
    };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });
    return Results.Redirect("/?staff=1");
});

app.MapGet("/auth/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return context.Request.Query.ContainsKey("updated")
        ? Results.Redirect("/auth/login?updated=1")
        : Results.Redirect("/");
});

app.MapStaticAssets();
app.MapGuestAccess();
app.MapStaffRecovery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

void ConfigureSessionCookie(CookieAuthenticationOptions options, string name)
{
    options.Cookie.Name = name;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
}
