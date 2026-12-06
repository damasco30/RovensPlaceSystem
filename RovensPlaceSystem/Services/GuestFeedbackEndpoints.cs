using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

internal static class GuestFeedbackEndpoints
{
    private const string VisitorCookie = "RovensPlace.FeedbackVisitor";
    private const string VisitorPurpose = "RovensPlace.FeedbackVisitor.v1";
    private sealed record Submission(GuestFeedbackTopic Topic, int Rating, string? Comment, bool VisitedResort);

    internal static void MapGuestFeedback(this WebApplication app)
    {
        var group = app.MapGroup("/guest/feedback").RequireRateLimiting("guest-feedback");
        group.MapGet("/token", IssueToken);
        group.MapPost("", SubmitAsync);
    }

    private static IResult IssueToken(HttpContext context, IAntiforgery antiforgery,
        IDataProtectionProvider protection, IWebHostEnvironment environment)
    {
        context.Response.Headers.CacheControl = "no-store";
        if (ReadVisitor(context, protection) is null)
        {
            var id = Guid.NewGuid().ToString("N");
            var protectedId = protection.CreateProtector(VisitorPurpose).Protect(id);
            context.Response.Cookies.Append(VisitorCookie, protectedId, new CookieOptions
            {
                HttpOnly = true,
                Secure = !environment.IsDevelopment() || context.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Path = "/guest/feedback"
            });
        }
        var tokens = antiforgery.GetAndStoreTokens(context);
        return Results.Ok(new { header = tokens.HeaderName, token = tokens.RequestToken });
    }

    private static async Task<IResult> SubmitAsync(HttpContext context, IAntiforgery antiforgery,
        IDataProtectionProvider protection, GuestFeedbackService feedback, Submission submission)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            return Error("Reload Resort information and try again.");
        }

        var browser = ReadVisitor(context, protection);
        if (browser is null)
            return Error("Enable cookies for this website and try again.");

        var guest = new ClaimsPrincipal(context.User.Identities.Where(identity =>
            identity.AuthenticationType == GuestEmailAccessService.AuthenticationScheme));
        var guestId = GuestEmailAccessService.GetGuestId(guest);
        var visitor = guestId.HasValue ? $"guest:{guestId:N}" : $"browser:{browser}";

        try
        {
            var saved = await feedback.SubmitAsync(submission.Topic, submission.Rating, submission.Comment,
                submission.VisitedResort, visitor, context.RequestAborted);
            return saved ? Results.NoContent() : Error("You’ve already submitted feedback for this category recently. Please try again later.",
                StatusCodes.Status429TooManyRequests);
        }
        catch (ArgumentException exception)
        {
            return Error(exception.Message);
        }
    }

    private static string? ReadVisitor(HttpContext context, IDataProtectionProvider protection)
    {
        if (!context.Request.Cookies.TryGetValue(VisitorCookie, out var cookie)) return null;
        try
        {
            var id = protection.CreateProtector(VisitorPurpose).Unprotect(cookie);
            return Guid.TryParseExact(id, "N", out _) ? id : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static IResult Error(string message, int status = StatusCodes.Status400BadRequest) =>
        Results.Json(new { error = message }, statusCode: status);
}
