namespace RovensPlaceSystem.Models;

public sealed class UnitMaintenance
{
    public int Id { get; set; }
    public int AccommodationUnitId { get; set; }
    public AccommodationUnit AccommodationUnit { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string Notice { get; set; } = "Under maintenance";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
