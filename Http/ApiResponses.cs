public static class ApiResponses
{
    public static IResult Error(int status, string message)
    {
        return Results.Json(new { error = message }, statusCode: status);
    }
}