namespace RovensPlaceSystem.Models;

public sealed class DailyIncomeEntry
{
    public DateOnly Date { get; init; }
    public decimal Received { get; init; }
    public decimal Refunded { get; init; }
}
