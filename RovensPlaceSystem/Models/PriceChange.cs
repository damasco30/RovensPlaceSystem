namespace RovensPlaceSystem.Models;

public sealed class PriceChange
{
    public int Id { get; init; }
    public int PriceRuleId { get; init; }
    public PriceRule PriceRule { get; init; } = null!;
    public decimal PreviousAmount { get; init; }
    public decimal NewAmount { get; init; }
    public string ChangedBy { get; init; } = "";
    public DateTime ChangedAtUtc { get; init; }
}
