namespace RovensPlaceSystem.Models;

public sealed record StayOption(string Id, int AccommodationTypeId, string Name, string Description, string Image, string? HomeDescription = null);

public static class AccommodationCatalog
{
    public static IReadOnlyList<StayOption> Stays { get; } = Array.AsReadOnly(new[]
    {
        new StayOption("single-kubo", 1, "Single Fan Kubo", "Fan-cooled accommodation for up to 6 guests.", "/images/Cottage%204.jpg"),
        new StayOption("twin-kubo", 2, "Twin Fan Kubo", "Two rooms, with space for 4–6 guests per room (8–12 guests total).", "/images/twin%20kubo%20a2.jpg"),
        new StayOption("aircon-room", 3, "Air-Conditioned Room", "Four air-conditioned rooms are available for rent across the first and second floors. Each room accommodates up to 10 guests. The rooms are behind the Fan Kubo Rooms, about 10–15 meters from the shore, with balconies where guests can see and hear the waves.", "/images/Room%202.jpg", "Four air-conditioned rooms are available for rent across the first and second floors. Each accommodates up to 10 guests and is about 10–15 meters from the shore."),
        new StayOption("open-cottage", 5, "Open Cottage · Day Tour", "Day-use access to the beach and open cottage.", "/images/Beach%20Cottages.jpg"),
        new StayOption("camping", 6, "Tent Camping", "Pitch your own tent after paying the resort entrance fee. Contact staff to confirm the latest arrangements.", "/images/cabongawan%20tent.jpg", "Bring your own tent and enjoy a beachside camping experience.")
    });

}
