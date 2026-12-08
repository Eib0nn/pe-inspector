// Cadastro, login, logout 
public static class AuthRoutes
{
    public static void Register(WebApplication app)
    {
        app.MapPost("/api/register", RegisterUser);
        app.MapPost("/api/login", Login);
        app.MapPost("/api/logout", Logout);
        app.MapGet("/api/me", Me);
    }

    // POST /api/register {name, email, password} ; 201
    static IResult RegisterUser(RegisterRequest data)
    {
        string name = (data.Name ?? "").Trim();
        string email = (data.Email ?? "").Trim().ToLower();
        string password = data.Password ?? "";

        if (name == "" || name.Length > 100)
            return ApiResponses.Error(400, "o nome deve ter entre 1 e 100 caracteres");
        if (!email.Contains('@') || email.Length > 200)
            return ApiResponses.Error(400, "email inválido");
        if (password.Length < 6 || password.Length > 72)   
            return ApiResponses.Error(400, "a senha deve ter entre 6 e 72 caracteres");

        using var connection = Banco.AbrirConexao();

        // 409 se email ja tiver sido usado
        using (var query = connection.CreateCommand())
        {
            query.CommandText = "SELECT id FROM usuarios WHERE email = @email";
            query.Parameters.AddWithValue("@email", email);
            if (query.ExecuteScalar() != null)
                return ApiResponses.Error(409, "este email já está cadastrado");
        }

        // grava a senha no banco em hash only
        using var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO usuarios (nome, email, senha_hash) VALUES (@name, @email, @hash);
            SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@hash", Passwords.Hash(password));
        int newId = Convert.ToInt32(command.ExecuteScalar());

        var user = new UserInfo { Id = newId, Name = name, Email = email };
        return Results.Json(user, statusCode: 201);
    }

    // POST /api/login {email, password} ; 200 + cookie de sessão
    static IResult Login(LoginRequest data, HttpContext context)
    {
        string email = (data.Email ?? "").Trim().ToLower();
        string password = data.Password ?? "";
        if (email == "" || password == "")
            return ApiResponses.Error(400, "informe email e senha");

        int userId = 0;
        string name = "";
        string storedHash = "";
        using (var connection = Banco.AbrirConexao())
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT id, nome, senha_hash FROM usuarios WHERE email = @email";
            command.Parameters.AddWithValue("@email", email);
            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                userId = reader.GetInt32(0);
                name = reader.GetString(1);
                storedHash = reader.GetString(2);
            }
        }

        if (userId == 0 || !Passwords.Verify(password, storedHash))
            return ApiResponses.Error(401, "email ou senha incorretos");

        string token = Auth.CreateSession(userId);
        context.Response.Cookies.Append(Auth.CookieName, token, Auth.SessionCookieOptions());

        return Results.Ok(new UserInfo { Id = userId, Name = name, Email = email });
    }

    // POST /api/logout ; apaga a sessão no servidor e o cookie no navegador 204
    static IResult Logout(HttpContext context)
    {
        string? token = context.Request.Cookies[Auth.CookieName];
        if (!string.IsNullOrEmpty(token)) Auth.DeleteSession(token);

        context.Response.Cookies.Delete(Auth.CookieName, Auth.SessionCookieOptions());
        return Results.NoContent();
    }

    // GET /api/me 
    static IResult Me(HttpContext context)
    {
        int userId = Auth.CurrentUserId(context);
        if (userId == 0) return ApiResponses.Error(401, "faça login para continuar");

        using var connection = Banco.AbrirConexao();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, nome, email FROM usuarios WHERE id = @id";
        command.Parameters.AddWithValue("@id", userId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return ApiResponses.Error(401, "faça login para continuar");

        return Results.Ok(new UserInfo { Id = reader.GetInt32(0), Name = reader.GetString(1), Email = reader.GetString(2) });
    }
}