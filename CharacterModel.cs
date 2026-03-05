using System.Text.Json.Serialization;

public class Character
{
    public string Name { get; set; }

    public bool? IsFemale { get; set; }
    public bool? IsMale { get; set; }
    public bool? IsFromGenshinImpact { get; set; }
    public bool? IsCommunist { get; set; }
    public bool? IsHistoricalFigure { get; set; }
}