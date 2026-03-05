using System.Text.Json.Serialization;

public class KnowledgeNode
{
    public string Question { get; set; }
    public string Guess { get; set; }

    public KnowledgeNode Yes { get; set; }
    public KnowledgeNode No { get; set; }

    [JsonIgnore]
    public bool IsGuess => Guess != null;
}