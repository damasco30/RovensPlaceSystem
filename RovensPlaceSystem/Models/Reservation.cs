namespace RovensPlaceSystem.Models;

public class Reservation
{
    public int Id { get; set; }
    public Guid? GuestAccountId { get; set; }
    public string GuestName { get; set; } = "";
    public string ContactNumber { get; set; } = "";
    public string? AlternateContact { get; set; }
    // Original booked dates remain unchanged when actual arrival or departure is recorded.
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public int GuestCount { get; set; }
    public int AccommodationTypeId { get; set; }
    public AccommodationType AccommodationType { get; set; } = null!;
    // A pending request has no assigned unit; staff assign one when they reserve/confirm it.
    public int? AccommodationUnitId { get; set; }
    public AccommodationUnit? AccommodationUnit { get; set; }
    public List<ReservationUnitAssignment> UnitAssignments { get; set; } = [];
    public List<ReservationRoomMove> RoomMoves { get; set; } = [];
    public string Status { get; set; } = "Pending";
    public ApprovalEmailStatus ApprovalEmailStatus { get; set; }
    public DateTime? ApprovalEmailStartedAtUtc { get; set; }
    public DateTime? CheckedInAtUtc { get; set; }
    public DateTime? CheckedOutAtUtc { get; set; }
    public bool IsArchived { get; set; }
    public string? SpecialRequests { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum ApprovalEmailStatus
{
    NotQueued,
    Queued,
    Sending,
    Sent,
    Failed,
    Unconfirmed,
    NoGuestEmail,
    Preview
}
