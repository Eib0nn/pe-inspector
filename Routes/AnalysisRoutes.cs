using System.Text.Json;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;

public static class AnalysisRoutes
{
    
    const string Columns =
        "id, apelido, notas, nome_arquivo, sha256, tamanho, arquitetura, formato, tipo, " +
        "subsistema, data_compilacao, entry_point, image_base, criado_em, secoes, usuario_id";

    public static void Register(WebApplication app)
    {
        app.MapGet("/api/analyses", List);
        app.MapGet("/api/analyses/{id:int}", GetById);
        app.MapPost("/api/analyses", Upload);

    }


    static IResult List(HttpContext context)
    {
        int userId = Auth.CurrentUserId(context);
        if (userId == 0) return ApiResponses.Error(401, "faça login para continuar");

        using var connection = Banco.AbrirConexao();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM analises WHERE usuario_id = @user ORDER BY id DESC";
        command.Parameters.AddWithValue("@user", userId);

        var analyses = new List<Analysis>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            analyses.Add(ReadAnalysis(reader, includeSections: false));
        }
        return Results.Ok(analyses);
    }

    static IResult GetById(int id, HttpContext context)
    {
        int userId = Auth.CurrentUserId(context);
        if (userId == 0) return ApiResponses.Error(401, "faça login para continuar");

        using var connection = Banco.AbrirConexao();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM analises WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return ApiResponses.Error(404, "análise não encontrada");
        if (reader.GetInt32(15) != userId) return ApiResponses.Error(403, "esta análise pertence a outro usuário");

        return Results.Ok(ReadAnalysis(reader, includeSections: true));
    }

    const long MaxFileSize = 10 * 1024 * 1024;   // 10 MB

    static async Task<IResult> Upload(HttpRequest request)
    {
        int userId = Auth.CurrentUserId(request.HttpContext);
        if (userId == 0) return ApiResponses.Error(401, "faça login para continuar");

        // validacao
        if (!request.HasFormContentType)
            return ApiResponses.Error(400, "envie o arquivo como multipart/form-data no campo 'file'");

        var form = await request.ReadFormAsync();
        var file = form.Files["file"];
        if (file == null || file.Length == 0)
            return ApiResponses.Error(400, "nenhum arquivo enviado no campo 'file'");
        if (file.Length > MaxFileSize)
            return ApiResponses.Error(413, "arquivo grande demais (máximo 10 MB)");

        string nickname = form["nickname"].ToString().Trim();
        if (nickname == "") nickname = file.FileName;   // sem apelido: usa o nome do arquivo
        if (nickname.Length > 100)
            return ApiResponses.Error(400, "o apelido deve ter no máximo 100 caracteres");

        // calcula o sha256
        byte[] bytes;
        using (var memory = new MemoryStream())
        {
            await file.CopyToAsync(memory);
            bytes = memory.ToArray();
        }
        string sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLower();

        // le os pe headers
        PeResult result;
        try
        {
            result = PeParser.Parse(bytes);
        }
        catch (InvalidPeException error)
        {
            return ApiResponses.Error(400, error.Message);
        }

        using var connection = Banco.AbrirConexao();

        // 409 se for o mesmo arquivo
        using (var query = connection.CreateCommand())
        {
            query.CommandText = "SELECT id FROM analises WHERE usuario_id = @user AND sha256 = @sha";
            query.Parameters.AddWithValue("@user", userId);
            query.Parameters.AddWithValue("@sha", sha256);
            object? existingId = query.ExecuteScalar();
            if (existingId != null)
                return ApiResponses.Error(409, $"você já analisou este arquivo (análise #{existingId})");
        }

        // grava no banco
        using var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO analises (usuario_id, apelido, nome_arquivo, sha256, tamanho, arquitetura,
                                  formato, tipo, subsistema, data_compilacao, entry_point, image_base, secoes)
            VALUES (@user, @nickname, @fileName, @sha, @size, @architecture,
                    @format, @type, @subsystem, @compiledAt, @entryPoint, @imageBase, @sections);
            SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("@user", userId);
        command.Parameters.AddWithValue("@nickname", nickname);
        command.Parameters.AddWithValue("@fileName", file.FileName);
        command.Parameters.AddWithValue("@sha", sha256);
        command.Parameters.AddWithValue("@size", file.Length);
        command.Parameters.AddWithValue("@architecture", result.Architecture);
        command.Parameters.AddWithValue("@format", result.Format);
        command.Parameters.AddWithValue("@type", result.Type);
        command.Parameters.AddWithValue("@subsystem", result.Subsystem);
        command.Parameters.AddWithValue("@compiledAt", result.CompiledAt);
        command.Parameters.AddWithValue("@entryPoint", result.EntryPoint);
        command.Parameters.AddWithValue("@imageBase", result.ImageBase);
        command.Parameters.AddWithValue("@sections", JsonSerializer.Serialize(result.Sections, JsonOptions));
        int newId = Convert.ToInt32(command.ExecuteScalar());

        // se der certo retorna 201 e a localizacao
        var created = FindById(connection, newId);
        return Results.Created($"/api/analyses/{newId}", created);
    }

    // acha uma analise pelo id (usado depois de criar ou alterar)
    static Analysis? FindById(SqliteConnection connection, int id)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM analises WHERE id = @id";
        command.Parameters.AddWithValue("@id", id);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        return ReadAnalysis(reader, includeSections: true);
    }

    static Analysis ReadAnalysis(SqliteDataReader reader, bool includeSections)
    {
        var analysis = new Analysis
        {
            Id = reader.GetInt32(0),
            Nickname = reader.GetString(1),
            Notes = reader.GetString(2),
            FileName = reader.GetString(3),
            Sha256 = reader.GetString(4),
            Size = reader.GetInt64(5),
            Architecture = reader.GetString(6),
            Format = reader.GetString(7),
            Type = reader.GetString(8),
            Subsystem = reader.GetString(9),
            CompiledAt = reader.GetString(10),
            EntryPoint = reader.GetString(11),
            ImageBase = reader.GetString(12),
            CreatedAt = reader.GetString(13),
        };
        if (includeSections)
        {
            analysis.Sections = JsonSerializer.Deserialize<List<Section>>(reader.GetString(14), JsonOptions);
        }
        return analysis;
    }
    static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}