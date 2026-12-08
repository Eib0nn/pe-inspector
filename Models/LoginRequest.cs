// POST / api / login: { "email": "...", "password": "..."}
public class LoginRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
}