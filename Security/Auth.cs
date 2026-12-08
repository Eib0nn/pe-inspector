using System.Security.Cryptography;
public static class Auth
{
    public const string CookieName = "session";

    // (respose: 401)
    public static int CurrentUserId(HttpContext context)
    {
        string? token = context.Request.Cookies[CookieName];
        if (string.IsNullOrEmpty(token)) return 0;   // request sem cookie

        using var connection = Banco.AbrirConexao();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT usuario_id FROM sessoes WHERE token = @token";
        command.Parameters.AddWithValue("@token", token);
        object? result = command.ExecuteScalar();
        if (result == null) return 0;                // token inválido ou sessão encerrada
        return Convert.ToInt32(result);
    }

    // cria uma sessão nova para o usuário e devolve o token
    public static string CreateSession(int userId)
    {
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower();

        using var connection = Banco.AbrirConexao();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO sessoes (token, usuario_id) VALUES (@token, @user)";
        command.Parameters.AddWithValue("@token", token);
        command.Parameters.AddWithValue("@user", userId);
        command.ExecuteNonQuery();
        return token;
    }

    public static void DeleteSession(string token)
    {
        using var connection = Banco.AbrirConexao();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM sessoes WHERE token = @token";
        command.Parameters.AddWithValue("@token", token);
        command.ExecuteNonQuery();
    }

    public static CookieOptions SessionCookieOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,                  
            Secure = true,                    
            SameSite = SameSiteMode.Strict,   
            Path = "/",
        };
    }
}