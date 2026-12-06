using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

internal sealed class StaffRecoveryService(RovensPlaceDbContext database, IPasswordHasher<ResortAccount> passwords,
    IDataProtectionProvider protection, BrevoEmailService mail)
{
    private static readonly TimeSpan LinkLifetime = TimeSpan.FromMinutes(15);
    private const string VerifyPurpose = "RovensPlace.StaffRecovery.Verify.v1";
    private const string ResetPurpose = "RovensPlace.StaffRecovery.Reset.v1";

    private sealed record LinkData(int Id, string Stamp, string Email);
    internal sealed record VerificationRequest(string Message, bool IsError, string? PreviewLink = null);

    internal async Task<ResortAccount?> GetSignedInAccountAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var role = user.IsInRole("Owner") ? "Owner" : "Staff";
        var stamp = user.FindFirstValue("SecurityStamp");
        if (!user.IsInRole(role) || string.IsNullOrWhiteSpace(stamp) ||
            !int.TryParse(user.FindFirstValue("AccountId"), out var id))
            return null;

        return await database.ResortAccounts.AsNoTracking().SingleOrDefaultAsync(
            account => account.Id == id && account.IsActive && account.Role == role && account.SecurityStamp == stamp,
            cancellationToken);
    }

    internal async Task<VerificationRequest> RequestVerificationAsync(ResortAccount account, string email,
        string currentPassword, CancellationToken cancellationToken)
    {
        if (!GuestEmailAccessService.TryNormalizeEmail(email, out email) || currentPassword.Length is < 1 or > 200)
            return new("Enter a valid email address and your current password.", true);

        if (passwords.VerifyHashedPassword(account, account.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
            return new("The current password is incorrect.", true);

        if (string.Equals(account.RecoveryEmail, email, StringComparison.OrdinalIgnoreCase))
            return new("This recovery address is already verified.", false);

        var demo = mail.IsPreviewAddress(email);
        if (!demo && !mail.IsConfigured)
            return new(mail.IsPreview ? "Use an example.com address to try recovery in preview."
                : "Recovery email delivery is temporarily unavailable.", true);

        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(-1);
        if (await Current(account).Where(item => item.RecoveryEmailRequestedAtUtc == null ||
                item.RecoveryEmailRequestedAtUtc <= cutoff)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RecoveryEmailRequestedAtUtc, now),
                cancellationToken) == 0)
            return new("Wait a minute before requesting another verification link.", true);

        var link = CreateLink(account, email, VerifyPurpose, "/auth/recovery-email/verify");
        if (demo)
            return new("Open the preview link to verify this test address.", false, link);

        var result = await mail.SendAsync(email, "Verify your Roven's Place staff recovery email",
            $"Confirm this recovery address within 15 minutes:\n{mail.SiteUrl}{link}\n\nUse the Staff or Admin account that requested the link. If you did not request this, you can ignore this email.",
            cancellationToken);
        return result == BrevoEmailService.SendResult.Accepted
            ? new("Check your inbox for the verification link. Your current recovery email stays active until you verify the new one.", false)
            : new("The verification email could not be confirmed. Check your inbox or try again in a minute.", true);
    }

    internal async Task<ResortAccount?> GetVerificationAccountAsync(string token, CancellationToken cancellationToken)
    {
        var data = ReadLink(token, VerifyPurpose);
        return data is null ? null : await database.ResortAccounts.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == data.Id && item.IsActive && item.SecurityStamp == data.Stamp, cancellationToken);
    }

    internal async Task<string?> VerifyEmailAsync(ResortAccount account, string token, CancellationToken cancellationToken)
    {
        var data = ReadLink(token, VerifyPurpose);
        if (data is null || account.Id != data.Id || account.SecurityStamp != data.Stamp)
            return null;

        // Changing the recovery address also invalidates previous verification and reset links.
        var stamp = Guid.NewGuid().ToString("N");
        var updated = await Current(account).ExecuteUpdateAsync(update => update
            .SetProperty(item => item.RecoveryEmail, data.Email)
            .SetProperty(item => item.SecurityStamp, stamp), cancellationToken);
        return updated == 1 ? stamp : null;
    }

    internal async Task<string?> RequestResetAsync(ClaimsPrincipal user, string username, string email,
        CancellationToken cancellationToken)
    {
        username = username.Trim();
        if (username.Length is < 3 or > 100 || !GuestEmailAccessService.TryNormalizeEmail(email, out email))
            return null;

        var normalizedUsername = username.ToUpperInvariant();
        var account = await database.ResortAccounts.AsNoTracking().SingleOrDefaultAsync(
            item => item.NormalizedUsername == normalizedUsername && item.IsActive, cancellationToken);
        if (account is null || !string.Equals(account.RecoveryEmail, email, StringComparison.OrdinalIgnoreCase))
            return null;

        var demo = mail.IsPreviewAddress(email);
        if (demo)
        {
            var signedIn = await GetSignedInAccountAsync(user, cancellationToken);
            if (signedIn?.Id != account.Id || signedIn.SecurityStamp != account.SecurityStamp)
                return null;
        }
        else if (!mail.IsConfigured)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var cutoff = now.AddMinutes(-2);
        if (await Current(account).Where(item => item.PasswordResetRequestedAtUtc == null ||
                item.PasswordResetRequestedAtUtc <= cutoff)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.PasswordResetRequestedAtUtc, now),
                cancellationToken) == 0)
            return null;

        var link = CreateLink(account, account.RecoveryEmail!, ResetPurpose, "/auth/reset-password");
        if (demo)
            return link;

        await mail.SendAsync(account.RecoveryEmail!, "Reset your Roven's Place staff password",
            $"Use this link within 15 minutes to reset your password:\n{mail.SiteUrl}{link}\n\nIf you did not request a reset, you can ignore this email.",
            cancellationToken);
        return null;
    }

    internal async Task<ResortAccount?> GetResetAccountAsync(string token, CancellationToken cancellationToken)
    {
        var data = ReadLink(token, ResetPurpose);
        return data is null ? null : await database.ResortAccounts.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == data.Id && item.SecurityStamp == data.Stamp && item.IsActive && item.RecoveryEmail == data.Email,
            cancellationToken);
    }

    internal async Task<bool> ResetPasswordAsync(ResortAccount account, string password, CancellationToken cancellationToken)
    {
        var stamp = Guid.NewGuid().ToString("N");
        var passwordHash = passwords.HashPassword(account, password);
        return await Current(account).ExecuteUpdateAsync(update => update
            .SetProperty(item => item.PasswordHash, passwordHash)
            .SetProperty(item => item.SecurityStamp, stamp), cancellationToken) == 1;
    }

    internal async Task<bool> ClearStaffRecoveryAsync(ClaimsPrincipal user, string username, CancellationToken cancellationToken)
    {
        await AccountService.RequireActiveOwnerAsync(database, user);
        username = username.Trim().ToUpperInvariant();
        var stamp = Guid.NewGuid().ToString("N");
        return await database.ResortAccounts
            .Where(item => item.NormalizedUsername == username && item.Role == "Staff" && item.IsActive)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.RecoveryEmail, (string?)null)
                .SetProperty(item => item.SecurityStamp, stamp), cancellationToken) == 1;
    }

    private IQueryable<ResortAccount> Current(ResortAccount account) => database.ResortAccounts
        .Where(item => item.Id == account.Id && item.IsActive && item.SecurityStamp == account.SecurityStamp);

    private string CreateLink(ResortAccount account, string email, string purpose, string path)
    {
        var data = JsonSerializer.Serialize(new LinkData(account.Id, account.SecurityStamp, email));
        var token = protection.CreateProtector(purpose).ToTimeLimitedDataProtector().Protect(data, LinkLifetime);
        return $"{path}#token={Uri.EscapeDataString(token)}";
    }

    private LinkData? ReadLink(string token, string purpose)
    {
        if (token.Length is < 1 or > 2000)
            return null;

        try
        {
            var data = protection.CreateProtector(purpose).ToTimeLimitedDataProtector().Unprotect(token);
            return JsonSerializer.Deserialize<LinkData>(data);
        }
        catch (Exception exception) when (exception is CryptographicException or JsonException)
        {
            return null;
        }
    }
}
