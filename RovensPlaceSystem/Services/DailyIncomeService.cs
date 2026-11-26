using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class DailyIncomeService(IServiceScopeFactory scopeFactory, AuthenticationStateProvider authentication)
{
    public const decimal MaximumAmount = 999_999_999.99m;

    public async Task<List<DailyIncomeEntry>> GetMonthAsync(DateOnly month)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = await GetOwnerDatabaseAsync(scope.ServiceProvider);
        var firstDay = new DateOnly(month.Year, month.Month, 1);
        var lastDay = new DateOnly(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
        return await database.DailyIncomeEntries.AsNoTracking()
            .Where(entry => entry.Date >= firstDay && entry.Date <= lastDay)
            .OrderBy(entry => entry.Date).ToListAsync();
    }

    public async Task<List<DateOnly>> GetSavedMonthsAsync()
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = await GetOwnerDatabaseAsync(scope.ServiceProvider);
        var dates = await database.DailyIncomeEntries.Select(entry => entry.Date).ToListAsync();
        return dates.Select(date => new DateOnly(date.Year, date.Month, 1)).Distinct().OrderDescending().ToList();
    }

    public async Task<bool> SaveDayAsync(DateOnly date, decimal received, decimal refunded, bool editing)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = await GetOwnerDatabaseAsync(scope.ServiceProvider);
        if (!IsValidAmount(received) || !IsValidAmount(refunded))
            throw new ArgumentException("Enter amounts from ₱0.00 to ₱999,999,999.99 with up to two decimal places.");

        if (editing)
        {
            return await database.DailyIncomeEntries.Where(entry => entry.Date == date)
                .ExecuteUpdateAsync(update => update.SetProperty(entry => entry.Received, received)
                    .SetProperty(entry => entry.Refunded, refunded)) == 1;
        }

        // A duplicate date can arrive from another admin session. Keep the saved row intact.
        return await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "DailyIncomeEntries" ("Date", "Received", "Refunded")
            VALUES ({date}, {received}, {refunded})
            ON CONFLICT ("Date") DO NOTHING
            """) == 1;
    }

    private async Task<RovensPlaceDbContext> GetOwnerDatabaseAsync(IServiceProvider services)
    {
        var user = (await authentication.GetAuthenticationStateAsync()).User;
        var stamp = user.FindFirstValue("SecurityStamp");
        if (user.Identity?.IsAuthenticated != true || !user.IsInRole("Owner") ||
            !int.TryParse(user.FindFirstValue("AccountId"), out var accountId) || string.IsNullOrWhiteSpace(stamp))
            throw new UnauthorizedAccessException("Admin sign-in is required.");

        var database = services.GetRequiredService<RovensPlaceDbContext>();
        if (!await database.ResortAccounts.AnyAsync(account => account.Id == accountId && account.IsActive &&
            account.Role == "Owner" && account.SecurityStamp == stamp))
            throw new UnauthorizedAccessException("Admin sign-in is required.");

        return database;
    }

    private static bool IsValidAmount(decimal amount) =>
        amount is >= 0m and <= MaximumAmount && decimal.Round(amount, 2) == amount;
}
