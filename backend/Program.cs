using IncidenciasFmo.Api.Data;
using IncidenciasFmo.Api.Helpers;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Respuesta en español cuando falla la validación automática del modelo
        options.InvalidModelStateResponseFactory = context =>
        {
            var campos = context.ModelState
                .Where(e => e.Value != null && e.Value.Errors.Count > 0)
                .Select(e => e.Key)
                .ToList();
            var detalle = campos.Count > 0 ? $" Revise: {string.Join(", ", campos)}." : string.Empty;
            return new BadRequestObjectResult(new
            {
                message = "Faltan datos obligatorios o alguno no tiene el formato correcto." + detalle
            });
        };
    });

// AppDbContext con PostgreSQL; una instancia por petición (cadena DefaultConnection)
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Manejador global de errores: PostgreSQL -> 4xx con su mensaje, sin conexión -> 503, otros -> 500
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        int status;
        string mensaje;

        var pg = ErroresPostgres.Encontrar(error);

        if (pg != null)
        {
            status = ErroresPostgres.CodigoHttp(pg);
            mensaje = ErroresPostgres.Mensaje(pg);
        }
        else if (error is NpgsqlException || error?.InnerException is NpgsqlException)
        {
            status = StatusCodes.Status503ServiceUnavailable;
            mensaje = "No se pudo conectar con la base de datos. Intente de nuevo en unos minutos.";
        }
        else
        {
            status = StatusCodes.Status500InternalServerError;
            mensaje = "Ocurrió un error inesperado en el servidor. Intente de nuevo.";
        }

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { message = mensaje });
    });
});

app.UseCors();

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    service = "IncidenciasFmo.Api",
    dataAccess = "Entity Framework Core + PL/pgSQL",
    timestamp = DateTime.UtcNow
}));

app.MapControllers();

app.Run();
