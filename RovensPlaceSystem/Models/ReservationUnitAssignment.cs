namespace RovensPlaceSystem.Models;

public sealed class ReservationUnitAssignment
{
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int AccommodationUnitId { get; set; }
    public AccommodationUnit AccommodationUnit { get; set; } = null!;
}
