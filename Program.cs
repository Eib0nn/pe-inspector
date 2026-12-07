var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

Banco.Inicializar();

app.MapGet("/", () => "to funcionando");

AnalysisRoutes.Register(app);

app.Run();