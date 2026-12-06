using System.Data;
using System.Globalization;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class GuestEmailAccessService(
    RovensPlaceDbContext database,
    IDataProtectionProvider protection,
    IConfiguration configuration,
    BrevoEmailService mail)
{
    internal const string AuthenticationScheme = "GuestEmail";
    public const string Role = "Guest";
    public const string AccountClaim = "GuestAccountId";
    public const string ExpiryClaim = "GuestSessionExpires";
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private const int MaxAttempts = 5;
    private readonly IDataProtector _codes = protection.CreateProtector("GuestEmailAccess.Code.v1");

    public static Guid? GetGuestId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.IsInRole(Role) &&
        long.TryParse(user.FindFirstValue(ExpiryClaim), out var expires) && expires > DateTimeOffset.UtcNow.ToUnixTimeSeconds() &&
        Guid.TryParse(user.FindFirstValue(AccountClaim), out var id) ? id : null;

    public bool IsDemoAddress(string email) => mail.IsPreviewAddress(email);

    public bool EmailConfigured => mail.IsConfigured;

    public static bool TryNormalizeEmail(string? value, out string email)
    {
        email = (value ?? "").Trim();
        return email.Length is > 0 and <= 254 && MailAddress.TryCreate(email, out var parsed) &&
            string.Equals(parsed.Address, email, StringComparison.Ordinal) && email.Contains('@');
    }

    public async Task<(Guid? Id, string? Error)> SendCodeAsync(string email, string? fullName, CancellationToken cancellationToken)
    {
        if (!IsDemoAddress(email) && !EmailConfigured)
            return (null, configuration.GetValue<bool>("PREVIEW_MODE")
                ? "Email delivery is not configured yet. Use an example.com address to try the preview."
                : "Guest email sign-in is temporarily unavailable.");

        var normalized = email.ToUpperInvariant();
        var now = DateTime.UtcNow;
        var id = Guid.NewGuid();
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        await using (var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken))
        {
            var challenge = await database.GuestEmailChallenges.FindAsync([normalized], cancellationToken);
            if (challenge is null)
            {
                challenge = new GuestEmailChallenge { NormalizedEmail = normalized, SendWindowStartUtc = now };
                database.GuestEmailChallenges.Add(challenge);
            }
            else if (challenge.SentAtUtc > now.AddMinutes(-1))
            {
                return (null, "Please wait one minute before requesting another code.");
            }
            else if (challenge.SendWindowStartUtc <= now.AddMinutes(-30))
            {
                challenge.SendWindowStartUtc = now;
                challenge.SendCount = 0;
            }

            if (challenge.SendCount >= 3)
                return (null, "Too many codes were requested. Please try again later.");

            challenge.Id = id;
            challenge.Email = email;
            challenge.FullName = fullName;
            challenge.ProtectedCode = _codes.Protect(code);
            challenge.SentAtUtc = now;
            challenge.ExpiresAtUtc = now.Add(CodeLifetime);
            challenge.SendCount++;
            challenge.Attempts = 0;
            challenge.Used = false;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        if (IsDemoAddress(email) || await SendEmailAsync(email, code, cancellationToken))
            return (id, null);

        return (null, "We couldn’t send a code right now. Please try again in a minute.");
    }

    public Task<GuestEmailChallenge?> GetChallengeAsync(Guid id, CancellationToken cancellationToken) =>
        database.GuestEmailChallenges.AsNoTracking().SingleOrDefaultAsync(challenge =>
            challenge.Id == id && !challenge.Used && challenge.ExpiresAtUtc > DateTime.UtcNow, cancellationToken);

    public string? GetDemoCode(GuestEmailChallenge challenge) =>
        IsDemoAddress(challenge.Email) ? ReadCode(challenge) : null;

    public async Task<(GuestAccount? Account, bool ExistingAccount, string? Error)> VerifyAsync(Guid id, string code, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var challenge = await database.GuestEmailChallenges.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (challenge is null || challenge.Used || challenge.ExpiresAtUtc <= DateTime.UtcNow)
            return (null, false, "That code has expired. Request a new code to continue.");
        if (challenge.Attempts >= MaxAttempts)
            return (null, false, "Too many incorrect attempts. Request a new code.");

        var expectedCode = ReadCode(challenge);
        if (expectedCode is null)
            return (null, false, "That code has expired. Request a new code to continue.");
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expectedCode), Encoding.UTF8.GetBytes(code)))
        {
            challenge.Attempts++;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (null, false, "That code didn’t match. Check your email and try again.");
        }

        challenge.Used = true;
        challenge.ProtectedCode = "";
        var account = await database.GuestAccounts.SingleOrDefaultAsync(item => item.NormalizedEmail == challenge.NormalizedEmail, cancellationToken);
        var existingAccount = account is not null;
        if (account is null && challenge.FullName is not null)
        {
            account = new GuestAccount
            {
                Id = Guid.NewGuid(),
                Email = challenge.Email,
                NormalizedEmail = challenge.NormalizedEmail,
                FullName = challenge.FullName,
                VerifiedAtUtc = DateTime.UtcNow
            };
            database.GuestAccounts.Add(account);
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (account, existingAccount, account is null ? "Create a guest account with this email before signing in." : null);
    }

    private string? ReadCode(GuestEmailChallenge challenge)
    {
        try { return _codes.Unprotect(challenge.ProtectedCode); }
        catch (CryptographicException) { return null; }
    }

    private async Task<bool> SendEmailAsync(string email, string code, CancellationToken cancellationToken) =>
        await mail.SendAsync(email, "Your Roven's Place Resort sign-in code",
            $"Your Roven's Place Resort sign-in code is {code}. It expires in 10 minutes. If you did not request it, you can ignore this email.",
            cancellationToken) == BrevoEmailService.SendResult.Accepted;
}
