namespace RovensPlaceSystem.Models;

public sealed class GuestAccount
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string NormalizedEmail { get; set; } = "";
    public string FullName { get; set; } = "";
    public DateTime VerifiedAtUtc { get; set; }
}

public sealed class GuestEmailChallenge
{
    public string NormalizedEmail { get; set; } = "";
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string? FullName { get; set; }
    public string ProtectedCode { get; set; } = "";
    public DateTime SentAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime SendWindowStartUtc { get; set; }
    public int SendCount { get; set; }
    public int Attempts { get; set; }
    public bool Used { get; set; }
}
