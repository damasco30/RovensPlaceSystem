using System.Threading.RateLimiting;
using RovensPlaceSystem.Models;

namespace RovensPlaceSystem.Services;

public sealed class RequestLimits : IDisposable
{
    private readonly PartitionedRateLimiter<string> staffSignIn = PartitionedRateLimiter.Create<string, string>(
        username => RateLimitPartition.GetFixedWindowLimiter(username, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 8,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0
        }));

    private readonly PartitionedRateLimiter<(string Visitor, GuestFeedbackTopic Topic)> feedback =
        PartitionedRateLimiter.Create<(string Visitor, GuestFeedbackTopic Topic), (string Visitor, GuestFeedbackTopic Topic)>(
            key => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 1,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0
            }));

    internal bool AllowStaffSignIn(string username) => IsAllowed(staffSignIn, username.Trim().ToUpperInvariant());

    internal bool AllowFeedback(string visitor, GuestFeedbackTopic topic) => IsAllowed(feedback, (visitor, topic));

    private static bool IsAllowed<T>(PartitionedRateLimiter<T> limits, T key)
    {
        using var lease = limits.AttemptAcquire(key);
        return lease.IsAcquired;
    }

    public void Dispose()
    {
        staffSignIn.Dispose();
        feedback.Dispose();
    }
}
