public class Section
{
    public string Name { get; set; } = "";
    public long VirtualSize { get; set; }
    public long RawSize { get; set; }              // tamanho ocupado dentro do arquivo
    public string Permissions { get; set; } = "";  // IE: RWX
}