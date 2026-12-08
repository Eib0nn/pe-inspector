using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        // culpa do cliente: 400
        if (exception is BadHttpRequestException badRequest)
        {
            context.Response.StatusCode = badRequest.StatusCode;
            await context.Response.WriteAsJsonAsync(new { error = "corpo da requisição inválido: confira o JSON enviado" });
            return;
        }

        // culpa do servidor: 500
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new { error = "erro interno do servidor" });
    });
});

app.UseHttpsRedirection(); // redirect de http pra https
Banco.Inicializar();

// UseDefaultFiles procura por padrao wwwroot (ASP.NET default)
app.UseDefaultFiles();
app.UseStaticFiles();
AuthRoutes.Register(app);
AnalysisRoutes.Register(app);

app.Run();