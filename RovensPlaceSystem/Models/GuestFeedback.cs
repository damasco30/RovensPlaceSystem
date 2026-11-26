namespace RovensPlaceSystem.Models;

public enum GuestFeedbackTopic
{
    Website,
    Resort
}

public sealed class GuestFeedback
{
    public int Id { get; init; }
    public GuestFeedbackTopic Topic { get; init; }
    public int Rating { get; init; }
    public string Comment { get; init; } = "";
    public DateTime SubmittedAtUtc { get; init; }
}
