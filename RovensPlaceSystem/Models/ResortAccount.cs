namespace RovensPlaceSystem.Models;

public class ResortAccount
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string NormalizedUsername { get; set; } = "";
    public string Role { get; set; } = "Staff";
    public string PasswordHash { get; set; } = "";
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public string? RecoveryEmail { get; set; }
    public DateTime? RecoveryEmailRequestedAtUtc { get; set; }
    public DateTime? PasswordResetRequestedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}
