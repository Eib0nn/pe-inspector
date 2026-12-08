// POST /api/register: {"name": "...", "email": "...", "password": "..."}
public class RegisterRequest
{
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
}