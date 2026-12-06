using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace RovensPlaceSystem.Services;

internal static class StaffRecoveryEndpoints
{
    private const string ResetRequested = "If the username and verified recovery email match, you’ll receive a password reset link.";
    private const string InvalidLink = "This link is invalid, expired, or already used. Request a new link to continue.";

    public static void MapStaffRecovery(this WebApplication app)
    {
        var auth = app.MapGroup("/auth");
        auth.MapGet("/recovery-email", RecoveryEmailAsync);
        auth.MapPost("/recovery-email", RequestVerificationAsync).RequireRateLimiting("staff-recovery-send");
        auth.MapGet("/recovery-email/verify", OpenVerificationLink);
        auth.MapPost("/recovery-email/check", CheckVerificationLinkAsync).RequireRateLimiting("staff-recovery-verify");
        auth.MapPost("/recovery-email/verify", VerifyEmailAsync).RequireRateLimiting("staff-recovery-verify");
        auth.MapPost("/recovery-email/clear-staff", ClearStaffRecoveryAsync).RequireRateLimiting("staff-recovery-verify");
        auth.MapGet("/forgot-password", (HttpContext context, IAntiforgery antiforgery) => ForgotPage(context, antiforgery));
        auth.MapPost("/forgot-password", RequestResetAsync).RequireRateLimiting("staff-recovery-send");
        auth.MapGet("/reset-password", OpenResetLink);
        auth.MapPost("/reset-password/check", CheckResetLinkAsync).RequireRateLimiting("staff-recovery-verify");
        auth.MapPost("/reset-password", ResetPasswordAsync).RequireRateLimiting("staff-recovery-verify");
    }

    private static async Task<IResult> RecoveryEmailAsync(HttpContext context, IAntiforgery antiforgery, StaffRecoveryService recovery)
    {
        var account = await recovery.GetSignedInAccountAsync(context.User, context.RequestAborted);
        return account is null ? Results.Redirect("/auth/login")
            : RecoveryPage(context, antiforgery, account.RecoveryEmail, account.Role == "Owner");
    }

    private static async Task<IResult> RequestVerificationAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return Results.BadRequest("Reload the recovery email page and try again.");
        var account = await recovery.GetSignedInAccountAsync(context.User, context.RequestAborted);
        if (account is null) return Results.Redirect("/auth/login");

        var result = await recovery.RequestVerificationAsync(account, form["email"].ToString(),
            form["password"].ToString(), context.RequestAborted);
        return RecoveryPage(context, antiforgery, account.RecoveryEmail, account.Role == "Owner",
            result.Message, result.IsError, result.PreviewLink);
    }

    private static IResult OpenVerificationLink(HttpContext context, IAntiforgery antiforgery) =>
        OpenLinkPage(context, antiforgery, "Confirm recovery email", "/auth/recovery-email/check",
            "Open the verification link from your email. If it has expired, request a new link from your recovery email settings.",
            "/auth/recovery-email", "Back to recovery email");

    private static async Task<IResult> CheckVerificationLinkAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return Results.BadRequest("Reopen your verification link and try again.");
        var token = form["token"].ToString();
        var target = await recovery.GetVerificationAccountAsync(token, context.RequestAborted);
        if (target is null) return InvalidVerificationPage(context);

        var current = await recovery.GetSignedInAccountAsync(context.User, context.RequestAborted);
        if (current?.Id != target.Id || current.SecurityStamp != target.SecurityStamp)
            return SignInPage(context, antiforgery, token);

        return Page(context, "Confirm recovery email", $$"""
            <p>Confirm this address for account recovery. You’ll sign in again after saving it.</p>
            <form method="post" action="/auth/recovery-email/verify">
                {{AntiforgeryField(context, antiforgery)}}
                <input type="hidden" name="token" value="{{Encode(token)}}">
                <button class="primary-button" type="submit">Verify recovery email</button>
            </form>
            """, "/auth/recovery-email", "Back to recovery email");
    }

    private static async Task<IResult> VerifyEmailAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return Results.BadRequest("Reopen your verification link and try again.");
        var account = await recovery.GetSignedInAccountAsync(context.User, context.RequestAborted);
        var token = form["token"].ToString();
        if (account is null)
            return await RetryVerificationSignInAsync(context, antiforgery, recovery, token);

        if (await recovery.VerifyEmailAsync(account, token, context.RequestAborted) is null)
            return await RetryVerificationSignInAsync(context, antiforgery, recovery, token);

        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Redirect("/auth/login?recovery=1");
    }

    internal static async Task<IResult> RetryVerificationSignInAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery, string token)
    {
        if (await recovery.GetVerificationAccountAsync(token, context.RequestAborted) is null)
            return InvalidVerificationPage(context);

        return SignInPage(context, antiforgery, token, "Use the username and password for the account that requested this verification link.");
    }

    private static IResult InvalidVerificationPage(HttpContext context) =>
        Page(context, "Confirm recovery email", Status(InvalidLink, true), "/auth/recovery-email", "Request a new verification link");

    internal static async Task<IResult> ThrottledSignInAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery, string token)
    {
        if (token.Length > 0 && await recovery.GetVerificationAccountAsync(token, context.RequestAborted) is null)
            return InvalidVerificationPage(context);

        return SignInPage(context, antiforgery, token.Length > 0 ? token : null,
            "Too many sign-in attempts for this username. Wait a few minutes and try again.", StatusCodes.Status429TooManyRequests);
    }

    internal static IResult SignInPage(HttpContext context, IAntiforgery antiforgery,
        string? verificationToken = null, string? error = null, int statusCode = StatusCodes.Status200OK)
    {
        var verifying = verificationToken is not null;
        var description = verifying
            ? "Sign in with the Staff or Admin account that requested the link to verify this recovery address."
            : "Staff accounts are created by the owner/admin.";
        if (!verifying && context.Request.Query.ContainsKey("error"))
            error = "The sign-in details were not recognized.";

        var message = verifying ? null
            : context.Request.Query.ContainsKey("reset") ? "Password reset. Sign in with your new password."
            : context.Request.Query.ContainsKey("recovery") ? "Recovery email verified. Sign in again to open the reservation desk."
            : context.Request.Query.ContainsKey("updated") ? "Admin login updated. Sign in with the new credentials." : null;
        var verificationField = verifying
            ? $"<input type=\"hidden\" name=\"verificationToken\" value=\"{Encode(verificationToken!)}\">" : "";
        var submit = verifying ? "Sign in and verify email" : "Sign in";

        return Page(context, verifying ? "Verify recovery email" : "Sign in", $$"""
            <p>{{description}}</p>{{Status(message, false)}}{{Status(error, true)}}
            <form method="post" action="/auth/login">
                {{AntiforgeryField(context, antiforgery)}}{{verificationField}}
                <label>Username<input name="username" autocomplete="username" required maxlength="100"></label>
                <label>Password<div class="password-field"><input id="login-password" name="password" type="password" autocomplete="current-password" required maxlength="200"><button class="password-toggle" type="button" aria-controls="login-password" aria-label="Show password" aria-pressed="false" title="Show password" onclick="toggleLoginPassword()"><span class="password-visibility-icon" aria-hidden="true"></span></button></div></label>
                <button class="primary-button" type="submit">{{submit}}</button>
            </form>
            <p><a href="/auth/forgot-password">Forgot password?</a></p>
            <script>
              function toggleLoginPassword() {
                const input = document.getElementById('login-password');
                const button = document.querySelector('.password-toggle');
                const reveal = input.type === 'password';
                const label = reveal ? 'Hide password' : 'Show password';
                input.type = reveal ? 'text' : 'password';
                button.setAttribute('title', label);
                button.setAttribute('aria-label', label);
                button.setAttribute('aria-pressed', String(reveal));
              }
            </script>
            """, "/", "Return to Roven's Place", statusCode);
    }

    private static async Task<IResult> ClearStaffRecoveryAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return Results.BadRequest("Reload the recovery email page and try again.");
        var owner = await recovery.GetSignedInAccountAsync(context.User, context.RequestAborted);
        if (owner?.Role != "Owner") return Results.Forbid();

        var username = form["username"].ToString().Trim();
        var cleared = username.Length is >= 3 and <= 100 &&
            await recovery.ClearStaffRecoveryAsync(context.User, username, context.RequestAborted);
        return RecoveryPage(context, antiforgery, owner.RecoveryEmail, true, cleared
            ? "Recovery address cleared. The staff member can sign in to verify a new one."
            : "No active staff account matches that username.", !cleared);
    }

    private static async Task<IResult> RequestResetAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return Results.BadRequest("Reload the password reset request page and try again.");
        var previewLink = await recovery.RequestResetAsync(context.User, form["username"].ToString(),
            form["email"].ToString(), context.RequestAborted);
        return ForgotPage(context, antiforgery, ResetRequested, previewLink);
    }

    private static async Task<IResult> ResetPasswordAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return Results.BadRequest("Reopen your password reset link and try again.");
        var token = form["token"].ToString();
        var account = await recovery.GetResetAccountAsync(token, context.RequestAborted);
        if (account is null) return Page(context, "Reset staff password", Status(InvalidLink, true), "/auth/forgot-password", "Request a new link");

        var password = form["password"].ToString();
        if (password.Length is < 8 or > 200 || password != form["confirmation"].ToString())
            return ResetPage(context, antiforgery, token, "Enter matching passwords with 8 to 200 characters.");

        if (!await recovery.ResetPasswordAsync(account, password, context.RequestAborted))
            return Page(context, "Reset staff password", Status(InvalidLink, true), "/auth/forgot-password", "Request a new link");

        if (context.User.FindFirstValue("AccountId") == account.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Redirect("/auth/login?reset=1");
    }

    private static IResult OpenResetLink(HttpContext context, IAntiforgery antiforgery) =>
        OpenLinkPage(context, antiforgery, "Reset staff password", "/auth/reset-password/check",
            "Open the link from your recovery email. If your link is missing or expired, request a new one.",
            "/auth/forgot-password", "Request a new link");

    private static IResult OpenLinkPage(HttpContext context, IAntiforgery antiforgery, string title, string action,
        string message, string back, string backLabel) =>
        Page(context, title, $$"""
            <p>{{Encode(message)}}</p>
            <form id="recovery-link-check" method="post" action="{{Encode(action)}}">
                {{AntiforgeryField(context, antiforgery)}}
                <input type="hidden" name="token" id="recovery-token">
            </form>
            <script>
              const token = new URLSearchParams(location.hash.slice(1)).get('token');
              if (token) {
                const form = document.getElementById('recovery-link-check');
                form.elements.token.value = token;
                history.replaceState(null, '', location.pathname);
                form.requestSubmit();
              }
            </script>
            """, back, backLabel);

    private static async Task<IResult> CheckResetLinkAsync(HttpContext context, IAntiforgery antiforgery,
        StaffRecoveryService recovery)
    {
        var form = await ReadFormAsync(context, antiforgery);
        if (form is null) return Results.BadRequest("Reopen your password reset link and try again.");
        var token = form["token"].ToString();
        return await recovery.GetResetAccountAsync(token, context.RequestAborted) is not null
            ? ResetPage(context, antiforgery, token)
            : Page(context, "Reset staff password", Status(InvalidLink, true), "/auth/forgot-password", "Request a new link");
    }

    private static IResult RecoveryPage(HttpContext context, IAntiforgery antiforgery, string? email, bool isOwner,
        string? message = null, bool isError = false, string? previewLink = null)
    {
        var status = email is null ? "Verify an email address to recover your account."
            : $"Verified recovery email: {Encode(email)}";
        var token = AntiforgeryField(context, antiforgery);
        var ownerTools = isOwner ? $$"""
            <hr><h2>Help a staff member</h2>
            <p>Clear an old recovery address if the staff member has lost access to it. This signs them out and expires old recovery links. They can sign in with their password and verify a new address.</p>
            <form method="post" action="/auth/recovery-email/clear-staff">
                {{token}}
                <label>Staff username<input name="username" required minlength="3" maxlength="100"></label>
                <button class="secondary-button" type="submit">Clear staff recovery email</button>
            </form>
            """ : "";

        return Page(context, "Recovery email", $$"""
            <p>{{status}}</p>{{Status(message, isError)}}{{PreviewLink(previewLink, "Open preview verification link")}}
            <form method="post" action="/auth/recovery-email">
                {{token}}
                <label>Recovery email address<input name="email" type="email" autocomplete="email" required maxlength="254"></label>
                <label>Current password<input name="password" type="password" autocomplete="current-password" required maxlength="200"></label>
                <button class="primary-button" type="submit">Send verification link</button>
            </form>
            {{ownerTools}}
            """, "/?staff=1", "Back to reservation desk");
    }

    private static IResult ForgotPage(HttpContext context, IAntiforgery antiforgery, string? message = null, string? previewLink = null) =>
        Page(context, "Forgot staff password?", $$"""
            <p>Enter your staff or Admin username and the recovery email you verified for that account.</p>
            {{Status(message, false)}}{{PreviewLink(previewLink, "Open preview reset link")}}
            <form method="post" action="/auth/forgot-password">
                {{AntiforgeryField(context, antiforgery)}}
                <label>Username<input name="username" autocomplete="username" required maxlength="100"></label>
                <label>Recovery email address<input name="email" type="email" autocomplete="email" required maxlength="254"></label>
                <button class="primary-button" type="submit">Send reset link</button>
            </form>
            """);

    private static IResult ResetPage(HttpContext context, IAntiforgery antiforgery, string token, string? error = null) =>
        Page(context, "Reset staff password", $$"""
            <p>Choose a new password for your staff or Admin account.</p>{{Status(error, true)}}
            <form method="post" action="/auth/reset-password">
                {{AntiforgeryField(context, antiforgery)}}
                <input type="hidden" name="token" id="recovery-token" value="{{Encode(token)}}">
                <label>New password<input name="password" type="password" autocomplete="new-password" required minlength="8" maxlength="200"></label>
                <label>Confirm new password<input name="confirmation" type="password" autocomplete="new-password" required minlength="8" maxlength="200"></label>
                <button class="primary-button" type="submit">Reset password</button>
            </form>
            """);

    private static IResult Page(HttpContext context, string title, string fields,
        string back = "/auth/login", string backLabel = "Back to staff sign-in", int statusCode = StatusCodes.Status200OK)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        return Results.Content($$"""
            <!doctype html><html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{Encode(title)}} · Roven's Place</title><link rel="stylesheet" href="/app.css"></head>
            <body><main class="auth-page"><a class="auth-home" href="{{Encode(back)}}">← {{Encode(backLabel)}}</a>
            <section class="form-card login-card"><p class="eyebrow">RESORT PERSONNEL</p><h1>{{Encode(title)}}</h1>
            {{fields}}</section></main></body></html>
            """, "text/html; charset=utf-8", statusCode: statusCode);
    }

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);
    private static string Status(string? message, bool isError) => message is null ? "" :
        $"<p class=\"{(isError ? "error" : "notice")}\" role=\"{(isError ? "alert" : "status")}\">{Encode(message)}</p>";
    private static string PreviewLink(string? link, string label) => link is null ? "" :
        $"<p><a href=\"{Encode(link)}\">{Encode(label)}</a></p>";
    private static string AntiforgeryField(HttpContext context, IAntiforgery antiforgery) =>
        $"<input type=\"hidden\" name=\"__RequestVerificationToken\" value=\"{Encode(antiforgery.GetAndStoreTokens(context).RequestToken ?? "")}\">";

    private static async Task<IFormCollection?> ReadFormAsync(HttpContext context, IAntiforgery antiforgery)
    {
        if (!context.Request.HasFormContentType) return null;
        try { await antiforgery.ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException) { return null; }
        return await context.Request.ReadFormAsync(context.RequestAborted);
    }
}
