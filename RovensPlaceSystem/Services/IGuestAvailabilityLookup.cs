namespace RovensPlaceSystem.Services;

/// <summary>
/// Read-only view of guest-facing accommodation availability.
/// The guest assistant receives this interface only; it has no reservation write operations.
/// </summary>
public interface IGuestAvailabilityLookup
{
    Task<GuestRoomReadiness> GetRoomReadinessAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GuestAvailabilityCount>> GetAvailabilityAsync(
        DateOnly checkIn,
        DateOnly checkOut,
        CancellationToken cancellationToken = default);
}

public sealed record GuestAvailabilityCount(string AccommodationName, int AvailableUnits, int TotalUnits);

public sealed record GuestRoomReadiness(int TotalRooms, int OccupiedRooms, int CleaningRooms, int BookableRooms);
