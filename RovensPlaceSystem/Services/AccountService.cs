using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class AccountService(
    RovensPlaceDbContext database,
    IPasswordHasher<ResortAccount> passwordHasher)
{
    internal static Task<string> RequireActiveOwnerAsync(RovensPlaceDbContext database, ClaimsPrincipal user) =>
        RequireActiveAccountAsync(database, user, "Owner", "Admin sign-in is required.");

    internal static Task<string> RequireActiveDeskAccountAsync(RovensPlaceDbContext database, ClaimsPrincipal user) =>
        RequireActiveAccountAsync(database, user, user.IsInRole("Owner") ? "Owner" : "Staff", "Staff sign-in is required.");

    private static async Task<string> RequireActiveAccountAsync(
        RovensPlaceDbContext database, ClaimsPrincipal user, string role, string error)
    {
        var stamp = user.FindFirstValue("SecurityStamp");
        if (user.Identity?.IsAuthenticated != true || !user.IsInRole(role) ||
            !int.TryParse(user.FindFirstValue("AccountId"), out var accountId) || string.IsNullOrWhiteSpace(stamp))
            throw new UnauthorizedAccessException(error);

        return await database.ResortAccounts.Where(account => account.Id == accountId && account.IsActive &&
                account.Role == role && account.SecurityStamp == stamp)
            .Select(account => account.Username).SingleOrDefaultAsync()
            ?? throw new UnauthorizedAccessException(error);
    }

    public async Task EnsureInitialOwnerAsync(CancellationToken cancellationToken = default)
    {
        if (await database.ResortAccounts.AnyAsync(account => account.Role == "Owner", cancellationToken))
            return;

        var owner = new ResortAccount
        {
            Username = "admin",
            NormalizedUsername = Normalize("admin"),
            Role = "Owner",
            IsActive = true
        };
        owner.PasswordHash = passwordHasher.HashPassword(owner, "12345");
        database.ResortAccounts.Add(owner);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<ResortAccount?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(username);
        var account = await database.ResortAccounts.SingleOrDefaultAsync(
            item => item.NormalizedUsername == normalized && item.IsActive, cancellationToken);
        if (account is null)
            return null;

        var result = passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
            return null;

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            account.PasswordHash = passwordHasher.HashPassword(account, password);

        return account;
    }

    public async Task<(bool Success, string Message)> UpdateOwnerCredentialsAsync(
        string signedInUsername,
        string currentPassword,
        string newUsername,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        newUsername = newUsername.Trim();
        var owner = await database.ResortAccounts.SingleOrDefaultAsync(
            account => account.NormalizedUsername == Normalize(signedInUsername) && account.Role == "Owner" && account.IsActive,
            cancellationToken);
        if (owner is null || passwordHasher.VerifyHashedPassword(owner, owner.PasswordHash, currentPassword) == PasswordVerificationResult.Failed)
            return (false, "The current password is incorrect.");
        if (!IsValidUsername(newUsername))
            return (false, "Choose a username with 3 to 100 characters.");
        if (newPassword.Length < 8 || newPassword.Length > 200)
            return (false, "Choose a new password with at least 8 characters.");

        var normalized = Normalize(newUsername);
        if (await database.ResortAccounts.AnyAsync(account => account.Id != owner.Id && account.NormalizedUsername == normalized, cancellationToken))
            return (false, "That username is already in use.");

        owner.Username = newUsername;
        owner.NormalizedUsername = normalized;
        owner.PasswordHash = passwordHasher.HashPassword(owner, newPassword);
        owner.SecurityStamp = Guid.NewGuid().ToString("N");
        await database.SaveChangesAsync(cancellationToken);
        return (true, "Admin login updated. Sign in again with the new credentials.");
    }

    public async Task<(bool Success, string Message)> CreateStaffAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        username = username.Trim();
        if (!IsValidUsername(username))
            return (false, "Choose a staff username with 3 to 100 characters.");
        if (password.Length < 8 || password.Length > 200)
            return (false, "Choose a staff password with at least 8 characters.");

        var normalized = Normalize(username);
        if (await database.ResortAccounts.AnyAsync(account => account.NormalizedUsername == normalized, cancellationToken))
            return (false, "That username is already in use.");

        var staff = new ResortAccount
        {
            Username = username,
            NormalizedUsername = normalized,
            Role = "Staff",
            IsActive = true
        };
        staff.PasswordHash = passwordHasher.HashPassword(staff, password);
        database.ResortAccounts.Add(staff);
        await database.SaveChangesAsync(cancellationToken);
        return (true, $"Staff account '{username}' created.");
    }

    public async Task<IReadOnlyList<(int Id, string Username, DateTime CreatedAtUtc, string? RecoveryEmail)>> GetStaffAccountsAsync(CancellationToken cancellationToken = default)
    {
        var accounts = await database.ResortAccounts.AsNoTracking()
            .Where(account => account.Role == "Staff" && account.IsActive)
            .OrderBy(account => account.Username)
            .Select(account => new { account.Id, account.Username, account.CreatedAtUtc, account.RecoveryEmail })
            .ToListAsync(cancellationToken);
        return accounts.Select(account => (account.Id, account.Username, account.CreatedAtUtc, MaskRecoveryEmail(account.RecoveryEmail))).ToList();
    }

    internal static string? MaskRecoveryEmail(string? email)
    {
        var separator = email?.LastIndexOf('@') ?? -1;
        return email is not null && separator > 0 ? $"{email[0]}•••{email[separator..]}" : null;
    }

    public async Task<bool> IsActiveAccountAsync(ClaimsPrincipal user, string requiredRole, CancellationToken cancellationToken = default) =>
        int.TryParse(user.FindFirstValue("AccountId"), out var accountId) &&
        user.IsInRole(requiredRole) && user.FindFirstValue("SecurityStamp") is { Length: > 0 } stamp &&
        await database.ResortAccounts.AsNoTracking().AnyAsync(
            account => account.Id == accountId && account.Role == requiredRole && account.IsActive && account.SecurityStamp == stamp,
            cancellationToken);

    public async Task<(bool Success, string Message)> DeleteStaffAccountAsync(int accountId, CancellationToken cancellationToken = default)
    {
        var staff = await database.ResortAccounts.SingleOrDefaultAsync(
            account => account.Id == accountId && account.Role == "Staff", cancellationToken);
        if (staff is null)
            return (false, "That staff account could not be found.");

        database.ResortAccounts.Remove(staff);
        await database.SaveChangesAsync(cancellationToken);
        return (true, $"Staff account '{staff.Username}' was deleted and can no longer sign in.");
    }

    private static string Normalize(string username) => username.Trim().ToUpperInvariant();
    private static bool IsValidUsername(string username) => username.Length is >= 3 and <= 100;
}
