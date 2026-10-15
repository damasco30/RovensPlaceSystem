namespace RovensPlaceSystem.Models;

public class AccommodationType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public List<AccommodationUnit> Units { get; set; } = [];
    public List<PriceRule> PriceRules { get; set; } = [];
}
