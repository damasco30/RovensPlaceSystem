using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class ApprovalEmailService(RovensPlaceDbContext database, BrevoEmailService mail)
{
    public Task<ApprovalEmailStatus> ReadStatusAsync(int id) => database.Reservations.AsNoTracking()
        .Where(reservation => reservation.Id == id)
        .Select(reservation => reservation.ApprovalEmailStatus).SingleOrDefaultAsync();

    public async Task<bool> RetryAsync(ClaimsPrincipal user, int id)
    {
        await AccountService.RequireActiveDeskAccountAsync(database, user);
        return await database.Reservations
            .Where(reservation => reservation.Id == id && !reservation.IsArchived &&
                reservation.Status == "Approved" && reservation.ApprovalEmailStatus == ApprovalEmailStatus.Failed)
            .ExecuteUpdateAsync(update => update.SetProperty(reservation => reservation.ApprovalEmailStatus,
                ApprovalEmailStatus.Queued)) == 1;
    }

    internal async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var stale = now.AddMinutes(-2);
        await database.Reservations
            .Where(reservation => reservation.ApprovalEmailStatus == ApprovalEmailStatus.Sending &&
                reservation.ApprovalEmailStartedAtUtc < stale)
            .ExecuteUpdateAsync(update => update.SetProperty(reservation => reservation.ApprovalEmailStatus,
                ApprovalEmailStatus.Unconfirmed), cancellationToken);

        var eligible = database.Reservations.Where(reservation =>
            reservation.ApprovalEmailStatus == ApprovalEmailStatus.Queued &&
            reservation.Status == "Approved" && !reservation.IsArchived);
        var id = await eligible.OrderBy(reservation => reservation.Id)
            .Select(reservation => (int?)reservation.Id).FirstOrDefaultAsync(cancellationToken);
        if (!id.HasValue)
            return false;

        // Claim the job before contacting Brevo so concurrent workers cannot send it twice.
        var claimed = await eligible.Where(reservation => reservation.Id == id.Value)
            .ExecuteUpdateAsync(update => update
                .SetProperty(reservation => reservation.ApprovalEmailStatus, ApprovalEmailStatus.Sending)
                .SetProperty(reservation => reservation.ApprovalEmailStartedAtUtc, now), cancellationToken);
        if (claimed == 0)
            return true;

        var reservation = await database.Reservations.AsNoTracking().Include(item => item.AccommodationType)
            .SingleAsync(item => item.Id == id.Value, cancellationToken);
        var result = await SendAsync(reservation, cancellationToken);
        await database.Reservations
            .Where(item => item.Id == id.Value && item.ApprovalEmailStatus == ApprovalEmailStatus.Sending)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ApprovalEmailStatus, result), cancellationToken);
        return true;
    }

    private async Task<ApprovalEmailStatus> SendAsync(Reservation reservation, CancellationToken cancellationToken)
    {
        if (reservation.Status != "Approved" || reservation.IsArchived)
            return ApprovalEmailStatus.NotQueued;

        var email = await database.GuestAccounts.Where(guest => guest.Id == reservation.GuestAccountId)
            .Select(guest => guest.Email).SingleOrDefaultAsync(cancellationToken);
        if (email is null)
            return ApprovalEmailStatus.NoGuestEmail;

        if (mail.IsPreviewAddress(email))
            return ApprovalEmailStatus.Preview;

        var checkIn = reservation.CheckInDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        var checkOut = reservation.CheckOutDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        var dates = reservation.AccommodationTypeId == 5
            ? $"Visit date: {checkIn} (day use)"
            : $"Check-in: {checkIn}\nCheckout: {checkOut}";
        var body = $"""
            Hello {reservation.GuestName},

            Roven's Place Resort has approved your reservation request.

            Request number: #{reservation.Id}
            Accommodation: {reservation.AccommodationType.Name}
            Guests: {reservation.GuestCount}
            {dates}

            For arrival times, changes, or questions, call or text 0927 995 7606 or 0906 107 8860 and mention your request number.

            Roven's Place Resort Reservations
            {mail.SiteUrl}/
            """;

        return await mail.SendAsync(email, $"Your Roven's Place reservation was approved · Request #{reservation.Id}",
            body, cancellationToken) switch
        {
            BrevoEmailService.SendResult.Accepted => ApprovalEmailStatus.Sent,
            BrevoEmailService.SendResult.Rejected => ApprovalEmailStatus.Failed,
            _ => ApprovalEmailStatus.Unconfirmed
        };
    }
}

internal sealed class ApprovalEmailWorker(IServiceScopeFactory scopes, ILogger<ApprovalEmailWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<ApprovalEmailService>();
                while (!stoppingToken.IsCancellationRequested && await service.ProcessNextAsync(stoppingToken))
                {
                }
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Could not process a reservation approval email.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
