using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using RovensPlaceSystem.Data;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class GuestFeedbackService(IServiceScopeFactory scopeFactory, AuthenticationStateProvider authentication, RequestLimits limits)
{
    public const int CommentLimit = 500;
    public const int PageSize = 20;

    public sealed record RatingSummary(GuestFeedbackTopic Topic, int Count, double Average);

    internal async Task<bool> SubmitAsync(GuestFeedbackTopic topic, int rating, string? comment, bool visitedResort,
        string visitor, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(topic))
            throw new ArgumentException("Choose Website experience or Resort experience.");
        if (rating is < 1 or > 5)
            throw new ArgumentException("Choose an overall rating from 1 to 5.");
        if (topic == GuestFeedbackTopic.Resort && !visitedResort)
            throw new ArgumentException("Confirm that you have visited Roven’s Place Resort to rate the resort experience.");
        var text = comment?.Trim() ?? "";
        if (text.Length > CommentLimit)
            throw new ArgumentException($"Keep your comment to {CommentLimit} characters or fewer.");
        if (!limits.AllowFeedback(visitor, topic))
            return false;

        await using var scope = scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>();
        database.GuestFeedbackEntries.Add(new GuestFeedback
        {
            Topic = topic,
            Rating = rating,
            Comment = text,
            SubmittedAtUtc = DateTime.UtcNow
        });
        await database.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Dictionary<GuestFeedbackTopic, RatingSummary>> ReadPublicRatingsAsync()
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        return await ReadRatingsAsync(scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>());
    }

    public async Task<(List<GuestFeedback> Entries, Dictionary<GuestFeedbackTopic, RatingSummary> Ratings)> ReadInboxAsync(
        GuestFeedbackTopic topic, int? beforeId = null)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<RovensPlaceDbContext>();
        await AccountService.RequireActiveOwnerAsync(database, (await authentication.GetAuthenticationStateAsync()).User);

        var ratings = await ReadRatingsAsync(database);
        var entries = await database.GuestFeedbackEntries.AsNoTracking()
            .Where(entry => entry.Topic == topic && (!beforeId.HasValue || entry.Id < beforeId.Value))
            .OrderByDescending(entry => entry.Id).Take(PageSize + 1).ToListAsync();

        return (entries, ratings);
    }

    private static Task<Dictionary<GuestFeedbackTopic, RatingSummary>> ReadRatingsAsync(RovensPlaceDbContext database) =>
        database.GuestFeedbackEntries
            .Where(entry => entry.Rating >= 1 && entry.Rating <= 5 &&
                (entry.Topic == GuestFeedbackTopic.Resort || entry.Topic == GuestFeedbackTopic.Website))
            .GroupBy(entry => entry.Topic)
            .Select(group => new RatingSummary(group.Key, group.Count(), group.Average(entry => entry.Rating)))
            .ToDictionaryAsync(summary => summary.Topic);
}
