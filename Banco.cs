using Microsoft.Data.Sqlite;

public static class Banco
{
    static readonly string CaminhoBanco = Environment.GetEnvironmentVariable("PEINSPECTOR_DB") ?? "peinspector.db";
    public static SqliteConnection AbrirConexao()
    {
        var conexao = new SqliteConnection($"Data Source = {CaminhoBanco}");
        conexao.Open();

        using var comando = conexao.CreateCommand();
        comando.CommandText = "PRAGMA foreign_keys = ON;";
        comando.ExecuteNonQuery();

        return conexao;
    }

    public static void Inicializar()
    {
        using var conexao = AbrirConexao();
        ExecutarScript(conexao, "db/schema.sql");
        ExecutarScript(conexao, "db/seed.sql");
    }

    static void ExecutarScript(SqliteConnection conexao, string caminho)
    {
        string sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory,caminho)); // onde ta compilado
        using var comando = conexao.CreateCommand();
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }
}