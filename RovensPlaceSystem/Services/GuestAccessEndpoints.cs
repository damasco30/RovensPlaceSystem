using System.Data.Common;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

internal static class GuestAccessEndpoints
{
    private const string ChallengeCookie = "RovensPlace.GuestChallenge";
    private sealed record ChallengeState(Guid Id, bool Signup, bool Resume);

    public static void MapGuestAccess(this WebApplication app)
    {
        var guest = app.MapGroup("/guest");
        guest.MapGet("/sign-up", (HttpContext context, IAntiforgery antiforgery, GuestEmailAccessService access) =>
            EmailPage(context, antiforgery, access, signup: true, Resume(context)));
        guest.MapGet("/sign-in", (HttpContext context, IAntiforgery antiforgery, GuestEmailAccessService access) =>
            EmailPage(context, antiforgery, access, signup: false, Resume(context)));
        guest.MapGet("/verify", async (HttpContext context, IAntiforgery antiforgery, IDataProtectionProvider protection, GuestEmailAccessService access) =>
        {
            var state = ReadState(context, protection);
            var challenge = state is null ? null : await access.GetChallengeAsync(state.Id, context.RequestAborted);
            return state is not null && challenge is not null
                ? CodePage(context, antiforgery, access, state, challenge)
                : EmailPage(context, antiforgery, access, state?.Signup ?? false, state?.Resume ?? false,
                    error: "Request a new email code to continue.");
        });
        guest.MapPost("/send-code", SendCodeAsync).RequireRateLimiting("guest-code-send");
        guest.MapPost("/resend", ResendCodeAsync).RequireRateLimiting("guest-code-send");
        guest.MapPost("/verify", VerifyAsync).RequireRateLimiting("guest-code-verify");
        guest.MapGet("/sign-out", async (HttpContext context) =>
        {
            await context.SignOutAsync(GuestEmailAccessService.AuthenticationScheme);
            return Results.Redirect("/");
        });
    }

    private static async Task<IResult> SendCodeAsync(HttpContext context, IAntiforgery antiforgery,
        IDataProtectionProvider protection, GuestEmailAccessService access)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return ExpiredForm();
        var signup = form["signup"] == "1";
        var resume = form["resume"] == "1";
        var fullName = signup ? form["fullName"].ToString().Trim() : null;
        if (!GuestEmailAccessService.TryNormalizeEmail(form["email"], out var email) ||
            (signup && fullName?.Length is not (>= 1 and <= 100)))
        {
            return EmailPage(context, antiforgery, access, signup, resume,
                email.Length <= 254 ? email : "", fullName?.Length <= 100 ? fullName : null,
                "Enter a valid email address and complete the required fields.");
        }

        return await IssueAsync(context, antiforgery, protection, access, signup, resume, email, fullName);
    }

    private static async Task<IResult> ResendCodeAsync(HttpContext context, IAntiforgery antiforgery,
        IDataProtectionProvider protection, GuestEmailAccessService access)
    {
        if (await ReadFormAsync(context, antiforgery) is null) return ExpiredForm();
        var state = ReadState(context, protection);
        var challenge = state is null ? null : await access.GetChallengeAsync(state.Id, context.RequestAborted);
        if (state is null || challenge is null)
        {
            return EmailPage(context, antiforgery, access, state?.Signup ?? false, state?.Resume ?? false,
                error: "Please request a new email code.");
        }
        return await IssueAsync(context, antiforgery, protection, access, state.Signup, state.Resume,
            challenge.Email, challenge.FullName, state, challenge);
    }

    private static async Task<IResult> IssueAsync(HttpContext context, IAntiforgery antiforgery,
        IDataProtectionProvider protection, GuestEmailAccessService access,
        bool signup, bool resume, string email, string? fullName,
        ChallengeState? previousState = null, GuestEmailChallenge? previousChallenge = null)
    {
        (Guid? Id, string? Error) result;
        try { result = await access.SendCodeAsync(email, fullName, context.RequestAborted); }
        catch (Exception exception) when (exception is DbException or DbUpdateException)
        {
            result = (null, "We couldn’t prepare a code right now. Please try again shortly.");
        }
        if (result.Id is not Guid id)
        {
            return previousState is not null && previousChallenge is not null
                ? CodePage(context, antiforgery, access, previousState, previousChallenge, result.Error)
                : EmailPage(context, antiforgery, access, signup, resume, email, fullName, result.Error);
        }

        var state = new ChallengeState(id, signup, resume);
        context.Response.Cookies.Append(ChallengeCookie, CookieProtection(protection).Protect(JsonSerializer.Serialize(state),
            GuestEmailAccessService.CodeLifetime), CookieOptions(context));
        return Results.Redirect(GuestUrl("/guest/verify", resume));
    }

    private static async Task<IResult> VerifyAsync(HttpContext context, IAntiforgery antiforgery,
        IDataProtectionProvider protection, GuestEmailAccessService access)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return ExpiredForm();
        var state = ReadState(context, protection);
        var challenge = state is null ? null : await access.GetChallengeAsync(state.Id, context.RequestAborted);
        if (state is null || challenge is null)
        {
            return EmailPage(context, antiforgery, access, state?.Signup ?? false, state?.Resume ?? Resume(context),
                error: "That code has expired. Request a new code.");
        }

        var code = form["code"].ToString().Trim();
        if (code.Length != 6 || !code.All(char.IsAsciiDigit))
            return CodePage(context, antiforgery, access, state, challenge, "Enter all six digits.");

        (GuestAccount? Account, bool ExistingAccount, string? Error) result;
        try { result = await access.VerifyAsync(state.Id, code, context.RequestAborted); }
        catch (Exception exception) when (exception is DbException or DbUpdateException)
        {
            return CodePage(context, antiforgery, access, state, challenge, "We couldn’t check that code. Please try again.");
        }

        if (result.Account is not { } account)
        {
            var current = await access.GetChallengeAsync(state.Id, context.RequestAborted);
            return current is null
                ? EmailPage(context, antiforgery, access, signup: true, state.Resume, challenge.Email, error: result.Error)
                : CodePage(context, antiforgery, access, state, current, result.Error);
        }

        var expires = DateTimeOffset.UtcNow.AddHours(8);
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Name, account.FullName),
            new Claim(ClaimTypes.Email, account.Email),
            new Claim(ClaimTypes.Role, GuestEmailAccessService.Role),
            new Claim(GuestEmailAccessService.AccountClaim, account.Id.ToString()),
            new Claim(GuestEmailAccessService.ExpiryClaim, expires.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture))
        ], GuestEmailAccessService.AuthenticationScheme);
        await context.SignInAsync(GuestEmailAccessService.AuthenticationScheme, new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = false, ExpiresUtc = expires });
        context.Response.Cookies.Delete(ChallengeCookie, CookieOptions(context));

        if (state.Signup && result.ExistingAccount)
            return Results.Redirect(state.Resume ? "/?resumeReservation=1&guestAccount=existing" : "/?guestAccount=existing");

        return Results.Redirect(state.Resume ? "/?resumeReservation=1" : "/");
    }

    private static IResult EmailPage(HttpContext context, IAntiforgery antiforgery, GuestEmailAccessService access,
        bool signup, bool resume, string email = "", string? fullName = null, string? error = null)
    {
        var title = signup ? "Create your account" : "Sign in to your account";
        var intro = resume
            ? "Verify your email to open Reservations and request a stay."
            : signup ? "Verify your email so you can request a stay." : "We’ll email you a one-time sign-in code.";
        var name = signup
            ? $"<label>Full name<input name=\"fullName\" autocomplete=\"name\" maxlength=\"100\" value=\"{Encode(fullName)}\" required></label>"
            : "";
        var signInReminder = signup
            ? $"<p class=\"guest-auth-note\">Already have a guest account? <a href=\"{GuestUrl("/guest/sign-in", resume)}\">Sign in with your existing email</a>.</p>"
            : "";
        var preview = context.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("PREVIEW_MODE");
        var demo = preview && !access.EmailConfigured
            ? "<p class=\"guest-auth-note\">Try the preview with an address such as guest@example.com.</p>"
            : "";
        var fields = $$"""
            <h1>{{title}}</h1>
            <p>{{intro}}</p>
            {{Error(error)}}
            <form method="post" action="/guest/send-code">
                {{Token(context, antiforgery)}}
                <input type="hidden" name="signup" value="{{(signup ? 1 : 0)}}">
                <input type="hidden" name="resume" value="{{(resume ? 1 : 0)}}">
                {{name}}
                <label>Email address<input type="email" name="email" autocomplete="email" maxlength="254" value="{{Encode(email)}}" placeholder="you@example.com" required></label>
                <button type="submit" class="primary-button">Email me a code</button>
            </form>
            {{signInReminder}}
            {{demo}}
            """;
        return Page(context, signup, resume, title, fields);
    }

    private static IResult CodePage(HttpContext context, IAntiforgery antiforgery, GuestEmailAccessService access,
        ChallengeState state, GuestEmailChallenge challenge, string? error = null)
    {
        var title = state.Signup ? "Verify your email" : "Check your email";
        var demoCode = access.GetDemoCode(challenge);
        var notice = demoCode is null
            ? $"Enter the six-digit code sent to <strong>{Encode(challenge.Email)}</strong>."
            : $"Preview code for <strong>{Encode(challenge.Email)}</strong> is <strong>{Encode(demoCode)}</strong>.";
        var token = Token(context, antiforgery);
        var fields = $$"""
            <h1>{{title}}</h1>
            <p>{{notice}}</p>
            {{Error(error)}}
            <form method="post" action="{{GuestUrl("/guest/verify", state.Resume)}}">
                {{token}}
                <label>Verification code<input name="code" type="text" inputmode="numeric" autocomplete="one-time-code" pattern="[0-9]{6}" maxlength="6" required></label>
                <button type="submit" class="primary-button">{{(state.Signup ? "Verify and create account" : "Verify and sign in")}}</button>
            </form>
            <div class="guest-auth-actions">
                <a href="{{GuestUrl(state.Signup ? "/guest/sign-up" : "/guest/sign-in", state.Resume)}}">Change email</a>
                <form method="post" action="/guest/resend">{{token}}<button type="submit" class="text-button">Resend code</button></form>
            </div>
            """;
        return Page(context, state.Signup, state.Resume, title, fields);
    }

    private static IResult Page(HttpContext context, bool signup, bool resume, string title, string fields)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        var html = $$"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{Encode(title)}} · Roven's Place Resort</title><link rel="stylesheet" href="/app.css"></head>
            <body>
              <header class="site-header guest-auth-header">
                <a class="brand" href="/"><span class="brand-mark" aria-hidden="true">R</span>
                <span><strong>ROVEN'S PLACE</strong><small>RESORT · PANGASINAN</small></span></a>
                <a href="/">Back to resort site</a>
              </header>
              <main class="guest-auth-page">
                <div class="guest-auth-photo" role="img" aria-label="Roven's Place Resort viewed from the beach at sunset"></div>
                <section class="guest-auth-panel login-card" aria-label="Guest account">
                  <nav class="guest-auth-tabs" aria-label="Guest account">
                    <a class="{{(signup ? "primary-button" : "secondary-button")}}" href="{{GuestUrl("/guest/sign-up", resume)}}"{{(signup ? " aria-current=\"page\"" : "")}}>Sign up</a>
                    <a class="{{(signup ? "secondary-button" : "primary-button")}}" href="{{GuestUrl("/guest/sign-in", resume)}}"{{(!signup ? " aria-current=\"page\"" : "")}}>Sign in</a>
                  </nav>
                  {{fields}}
                </section>
              </main>
            </body>
            </html>
            """;
        return Results.Content(html, "text/html; charset=utf-8");
    }

    private static string Error(string? error) => error is null ? "" : $"<p class=\"error\" role=\"alert\">{Encode(error)}</p>";
    private static string Encode(string? value) => HtmlEncoder.Default.Encode(value ?? "");
    private static string GuestUrl(string path, bool resume) => resume ? path + "?resume=1" : path;
    private static bool Resume(HttpContext context) => context.Request.Query["resume"] == "1";
    private static IResult ExpiredForm() => Results.BadRequest("The sign-in page expired. Reload it and try again.");
    private static string Token(HttpContext context, IAntiforgery antiforgery) =>
        $"<input type=\"hidden\" name=\"__RequestVerificationToken\" value=\"{Encode(antiforgery.GetAndStoreTokens(context).RequestToken)}\">";

    private static async Task<IFormCollection?> ReadFormAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (!context.Request.HasFormContentType) return null;
        try
        {
            await antiforgery.ValidateRequestAsync(context);
            return await context.Request.ReadFormAsync(context.RequestAborted);
        }
        catch (AntiforgeryValidationException) { return null; }
    }

    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        Secure = !context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() || context.Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/guest",
        MaxAge = GuestEmailAccessService.CodeLifetime
    };

    private static ITimeLimitedDataProtector CookieProtection(IDataProtectionProvider protection) =>
        protection.CreateProtector("GuestEmailAccess.Cookie.v1").ToTimeLimitedDataProtector();

    private static ChallengeState? ReadState(HttpContext context, IDataProtectionProvider protection)
    {
        if (!context.Request.Cookies.TryGetValue(ChallengeCookie, out var cookie)) return null;
        try { return JsonSerializer.Deserialize<ChallengeState>(CookieProtection(protection).Unprotect(cookie)); }
        catch (Exception exception) when (exception is CryptographicException or JsonException) { return null; }
    }
}
