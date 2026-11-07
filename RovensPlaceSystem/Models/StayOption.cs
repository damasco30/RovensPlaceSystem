namespace RovensPlaceSystem.Models;

public sealed record StayOption(string Id, string Name, string Description, string RateSummary, string Image, string? HomeDescription = null);

public static class AccommodationCatalog
{
    public static IReadOnlyList<StayOption> Stays { get; } = Array.AsReadOnly(new[]
    {
        new StayOption("single-kubo", "Single Fan Kubo", "Fan-cooled accommodation for up to 6 guests.", "₱1,500 for 2–3 guests; ₱2,000 for 4; ₱2,500 for 5–6 guests per day.", "/images/Cottage%204.jpg"),
        new StayOption("twin-kubo", "Twin Fan Kubo", "Two rooms, with space for 4–6 guests per room (8–12 guests total).", "₱3,500 per Twin Fan Kubo.", "/images/twin%20kubo%20a2.jpg"),
        new StayOption("aircon-room", "Air-Conditioned Room", "The resort has six rooms in total, including four air-conditioned rooms located across the first and second floors. Each air-conditioned room accommodates up to 10 guests. The rooms are behind the Fan Kubo Rooms, about 10–15 meters from the shore, with balconies where guests can see and hear the waves.", "₱5,000 per day.", "/images/Room%202.jpg", "Four air-conditioned rooms are available across the first and second floors. Each accommodates up to 10 guests and is about 10–15 meters from the shore."),
        new StayOption("open-cottage", "Open Cottage · Day Tour", "Day-use access to the beach and open cottage.", "₱500 per day.", "/images/Beach%20Cottages.jpg"),
        new StayOption("camping", "Tent Camping", "Pitch your own tent after paying the resort entrance fee. Contact staff to confirm the latest arrangements.", "₱100 entrance fee per guest; tent pitching is included. Please confirm current rates with the resort.", "/images/cabongawan%20tent.jpg", "Bring your own tent and enjoy a beachside camping experience.")
    });

    public static string AssistantAccommodationInformation => string.Join(
        "\n",
        Stays.Select(stay => $"- {stay.Name}: {stay.Description} Rate information: {stay.RateSummary}"));
}
