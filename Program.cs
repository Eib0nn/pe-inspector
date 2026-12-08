var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new { error = "erro interno do servidor" });
    });
});

Banco.Inicializar();

app.MapGet("/", () => "to funcionando");

AnalysisRoutes.Register(app);

app.Run();