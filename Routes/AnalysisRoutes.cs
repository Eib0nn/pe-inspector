using System.Text.Json;
using Microsoft.Data.Sqlite;

public static class AnalysisRoutes
{
    
    const string Columns =
        "id, apelido, notas, nome_arquivo, sha256, tamanho, arquitetura, formato, tipo, " +
        "subsistema, data_compilacao, entry_point, image_base, criado_em, secoes, usuario_id";

    public static void Register(WebApplication app)
    {
        app.MapGet("/api/analyses", List);
        app.MapGet("/api/analyses/{id:int}", GetById);
        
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