namespace RovensPlaceSystem.Models;

public class AccommodationUnit
{
    public int Id { get; set; }
    public int AccommodationTypeId { get; set; }
    public AccommodationType AccommodationType { get; set; } = null!;
    // Internal unit codes help staff distinguish identical rooms; they need not be guest-facing names.
    public string UnitCode { get; set; } = "";
    public int RoomCount { get; set; } = 1;
    public int? MinimumGuests { get; set; }
    public int? MaximumGuests { get; set; }
    public bool IsActive { get; set; } = true;
    public bool NeedsCleaning { get; set; }
}
