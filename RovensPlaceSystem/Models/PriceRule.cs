namespace RovensPlaceSystem.Models;

public class PriceRule
{
    public int Id { get; set; }
    public int AccommodationTypeId { get; set; }
    public AccommodationType AccommodationType { get; set; } = null!;
    public int? MinimumGuests { get; set; }
    public int? MaximumGuests { get; set; }
    public decimal Amount { get; set; }
    // Examples: "PerDay" for the Single Kubo tiers or "Flat" for the Twin Kubo.
    public string RateBasis { get; set; } = "";
    // Null means the duration for this rule has not been confirmed.
    public string? Period { get; set; }
    public bool IsActive { get; set; } = true;
}
