using System.Text.Json.Serialization;

// analise ---> JSON
public class Analysis
{
    public int Id { get; set; }
    public string Nickname { get; set; } = "";
    public string Notes { get; set; } = "";
    public string FileName { get; set; } = "";
    public string Sha256 { get; set; } = "";
    public long Size { get; set; }
    public string Architecture { get; set; } = "";
    public string Format { get; set; } = "";
    public string Type { get; set; } = "";
    public string Subsystem { get; set; } = "";
    public string CompiledAt { get; set; } = "";
    public string EntryPoint { get; set; } = "";
    public string ImageBase { get; set; } = "";
    public string CreatedAt { get; set; } = "";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<Section>? Sections { get; set; }
}