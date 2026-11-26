namespace RovensPlaceSystem.Models;

public sealed class ReservationRoomMove
{
    public int Id { get; init; }
    public int ReservationId { get; init; }
    public Reservation Reservation { get; init; } = null!;
    public string PreviousRoom { get; init; } = "";
    public string ReplacementRoom { get; init; } = "";
    public string Reason { get; init; } = "";
    public string ChangedBy { get; init; } = "";
    public DateTime ChangedAtUtc { get; init; }
    public bool GuestRequested { get; init; }
    public decimal AdditionalCharge { get; init; }
}
