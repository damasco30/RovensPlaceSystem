using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class AccommodationPricingService(IServiceScopeFactory scopeFactory, AuthenticationStateProvider authentication)
{
    public const decimal MaximumAmount = 99_999_999.99m;
    public sealed record PriceEdit(int Id, decimal PublishedAmount, decimal Amount);

    public async Task<List<PriceRule>> GetPublishedRatesAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await ActivePrices(scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>())
            .AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<(List<PriceRule> Rates, List<PriceChange> History)> GetEditorAsync(int typeId)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>();
        await AccountService.RequireActiveOwnerAsync(database, (await authentication.GetAuthenticationStateAsync()).User);
        var rates = await ActivePrices(database).AsNoTracking().Where(rate => rate.AccommodationTypeId == typeId).ToListAsync();
        var history = await database.PriceChanges.AsNoTracking().Include(change => change.PriceRule)
            .Where(change => change.PriceRule.AccommodationTypeId == typeId)
            .OrderByDescending(change => change.ChangedAtUtc).ThenByDescending(change => change.Id).Take(20).ToListAsync();
        return (rates, history);
    }

    public async Task PublishAsync(int typeId, IReadOnlyList<PriceEdit> edits)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>();
        var user = (await authentication.GetAuthenticationStateAsync()).User;
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var admin = await AccountService.RequireActiveOwnerAsync(database, user);
        if (edits.Any(edit => edit.Amount is < 0m or > MaximumAmount || decimal.Round(edit.Amount, 2) != edit.Amount))
            throw new ArgumentException("Enter amounts from ₱0.00 to ₱99,999,999.99 with up to two decimal places.");

        var rates = await ActivePrices(database).Where(rate => rate.AccommodationTypeId == typeId).ToListAsync();
        var byId = edits.ToDictionary(edit => edit.Id);
        if (rates.Count == 0 || rates.Count != byId.Count || rates.Any(rate =>
                !byId.TryGetValue(rate.Id, out var edit) || edit.PublishedAmount != rate.Amount))
            throw new InvalidOperationException("The published rates changed. Reload the editor and try again.");

        var changedAt = DateTime.UtcNow;
        foreach (var rate in rates)
        {
            var amount = byId[rate.Id].Amount;
            if (amount == rate.Amount) continue;
            database.PriceChanges.Add(new PriceChange
            {
                PriceRuleId = rate.Id,
                PreviousAmount = rate.Amount,
                NewAmount = amount,
                ChangedBy = admin,
                ChangedAtUtc = changedAt
            });
            rate.Amount = amount;
        }

        await database.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public static string FormatAmount(decimal amount) => $"₱{amount.ToString("#,0.##", CultureInfo.InvariantCulture)}";

    public static string RateLabel(PriceRule rate) => rate switch
    {
        { MinimumGuests: int minimum, MaximumGuests: int maximum } when minimum == maximum => $"{minimum} guests",
        { MinimumGuests: int minimum, MaximumGuests: int maximum } => $"{minimum}–{maximum} guests",
        { RateBasis: "PerGuest" } => "Entrance fee",
        _ => "Standard rate"
    };

    public static string FormatRate(PriceRule rate, decimal amount)
    {
        var price = FormatAmount(amount);
        if (rate.MinimumGuests.HasValue) return $"{price} per day for {RateLabel(rate)}";
        if (rate.RateBasis == "PerGuest") return $"{price} entrance fee per guest; tent pitching is included";
        if (rate.Period == "PerDay") return $"{price} per day";
        return $"{price} per Twin Fan Kubo";
    }

    public static string DescribeRates(int typeId, IEnumerable<PriceRule> rates)
    {
        var summaries = rates.Where(rate => rate.AccommodationTypeId == typeId)
            .Select(rate => FormatRate(rate, rate.Amount)).ToList();
        return summaries.Count == 0 ? "Contact the resort to confirm the current rate." : string.Join(". ", summaries) + ".";
    }

    private static IOrderedQueryable<PriceRule> ActivePrices(RovensPlaceDbContext database) =>
        database.PriceRules.Where(rate => rate.IsActive && rate.AccommodationType.IsActive).OrderBy(rate => rate.Id);
}
