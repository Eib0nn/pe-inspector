// output do parser
public class PeResult
{
    public string Architecture { get; set; } = "";
    public string Format { get; set; } = "";
    public string Type { get; set; } = "";
    public string Subsystem { get; set; } = "";
    public string CompiledAt { get; set; } = "";
    public string EntryPoint { get; set; } = "";
    public string ImageBase { get; set; } = "";
    public List<Section> Sections { get; set; } = new();
}