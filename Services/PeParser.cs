// Mapa do arquivo:
//   [DOS Header]  starta com "MZ"; encontra a signature PE
//   [PE signature]  "PE\0\0"
//   [COFF header] 20 bytes: arquitetura, n. de seções, etc...
//   [Optional Header] entry point, image base, subsystem, etc...
//   [Section table] 40 bytes por seção
//   https://learn.microsoft.com/en-us/windows/win32/debug/pe-format

public static class PeParser
{
    public static PeResult Parse(byte[] bytes)
    {
        try
        {
            return Read(bytes);
        }
        catch (EndOfStreamException)
        {
            
            throw new InvalidPeException("erro: PE headers estão incompletos");
        }
    }

    static PeResult Read(byte[] bytes)
    {
        // BinaryReader lê números little-endian (o formato do PE) direto dos bytes
        using var reader = new BinaryReader(new MemoryStream(bytes));

        // DOS Header
        ushort dosSignature = reader.ReadUInt16();
        if (dosSignature != 0x5A4D)   // 
            throw new InvalidPeException("não é um executável do windows (não começa com MZ)");

        reader.BaseStream.Position = 0x3C;
        int peOffset = reader.ReadInt32();   // e_lfanew (starting point do PE)
        if (peOffset < 0 || peOffset > bytes.Length - 4)
            throw new InvalidPeException("posição do header inválida");

        // PE signature
        reader.BaseStream.Position = peOffset;
        uint peSignature = reader.ReadUInt32();
        if (peSignature != 0x00004550)   // "PE\0\0"
            throw new InvalidPeException("sem PE sign");

        // COFF header
        ushort machine = reader.ReadUInt16();
        ushort sectionCount = reader.ReadUInt16();
        uint timestamp = reader.ReadUInt32();           
        reader.ReadUInt32();                            // PointerToSymbolTable 
        reader.ReadUInt32();                            // NumberOfSymbols 
        ushort optionalHeaderSize = reader.ReadUInt16();
        ushort characteristics = reader.ReadUInt16();

        // Optional header
        long optionalStart = reader.BaseStream.Position;
        ushort magic = reader.ReadUInt16();   // 0x10B = PE32 (32 bits), 0x20B = PE32+ (64 bits)
        if (magic != 0x10B && magic != 0x20B)
            throw new InvalidPeException("cabeçalho opcional desconhecido");

        reader.BaseStream.Position = optionalStart + 16;
        uint entryPoint = reader.ReadUInt32();

        ulong imageBase;
        if (magic == 0x10B)
        {
            reader.BaseStream.Position = optionalStart + 28;
            imageBase = reader.ReadUInt32();   // 4 bytes no PE32
        }
        else
        {
            reader.BaseStream.Position = optionalStart + 24;
            imageBase = reader.ReadUInt64();   // 8 bytes no PE32+
        }

        reader.BaseStream.Position = optionalStart + 68;
        ushort subsystem = reader.ReadUInt16();

        // Sections table
        reader.BaseStream.Position = optionalStart + optionalHeaderSize;
        var sections = new List<Section>();
        for (int i = 0; i < sectionCount; i++)
        {
            byte[] nameBytes = reader.ReadBytes(8);
            uint virtualSize = reader.ReadUInt32();
            reader.ReadUInt32();                        // VirtualAddress 
            uint rawSize = reader.ReadUInt32();
            reader.ReadBytes(16);                       // SizeOfRawData; PointerToRawData; PointerToRelocations; PointerToLinenumbers
            uint flags = reader.ReadUInt32();

            sections.Add(new Section
            {
                Name = System.Text.Encoding.ASCII.GetString(nameBytes).TrimEnd('\0'),
                VirtualSize = virtualSize,
                RawSize = rawSize,
                Permissions = PermissionsOf(flags),
            });
        }

        return new PeResult
        {
            Architecture = ArchitectureName(machine),
            Format = magic == 0x10B ? "PE32" : "PE32+",
            Type = (characteristics & 0x2000) != 0 ? "DLL" : "EXE",   // flag IMAGE_FILE_DLL
            Subsystem = SubsystemName(subsystem),
            CompiledAt = DateTimeOffset.FromUnixTimeSeconds(timestamp).ToString("yyyy-MM-dd HH:mm:ss"),
            EntryPoint = "0x" + entryPoint.ToString("X"),
            ImageBase = "0x" + imageBase.ToString("X"),
            Sections = sections,
        };
    }

    static string ArchitectureName(ushort machine)
    {
        switch (machine)
        {
            case 0x014C: return "x86";
            case 0x8664: return "x64";
            case 0xAA64: return "ARM64";
            case 0x01C4: return "ARM";
            default: return "unknown (0x" + machine.ToString("X4") + ")";
        }
    }

    static string SubsystemName(ushort subsystem)
    {
        switch (subsystem)
        {
            case 1: return "Native";
            case 2: return "GUI";
            case 3: return "Console";
            case 10: return "EFI";
            default: return "Other (" + subsystem + ")";
        }
    }

    static string PermissionsOf(uint flags)
    {
        string r = (flags & 0x40000000) != 0 ? "R" : "-";
        string w = (flags & 0x80000000) != 0 ? "W" : "-";
        string x = (flags & 0x20000000) != 0 ? "X" : "-";
        return r + w + x;
    }
}