using Huellitas.Web.Nucleo;
using Microsoft.AspNetCore.OutputCaching;

const int TamanoMaximoDePagina = 100;
const string EtiquetaAgenda = "agenda";

var builder = WebApplication.CreateBuilder(args);

var baseDeDatos = new BaseDeDatos(builder.Configuration.GetConnectionString("Huellitas")!);
baseDeDatos.CrearTablas();
builder.Services.AddSingleton(baseDeDatos);
builder.Services.AddSingleton<RepositorioCitas>();
builder.Services.AddSingleton<ColaDeMensajes>();
builder.Services.AddOutputCache();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseOutputCache();

app.MapPost("/citas", async (SolicitudCita solicitud, RepositorioCitas citas, IOutputCacheStore cache, CancellationToken cancelar) =>
{
    var error = ReglasAgenda.Validar(solicitud);
    if (error is not null) return Results.BadRequest(error);

    var cita = citas.Agendar(solicitud);
    if (cita is null) return Results.Conflict("Ese horario ya está ocupado.");

    await cache.EvictByTagAsync(EtiquetaAgenda, cancelar);
    return Results.Created($"/citas/{cita.Id}", cita);
});

app.MapGet("/citas", (DateOnly fecha, RepositorioCitas citas, int pagina = 1, int tamano = 20) =>
{
    if (pagina < 1 || tamano < 1 || tamano > TamanoMaximoDePagina)
        return Results.BadRequest($"La página empieza en 1 y el tamaño va de 1 a {TamanoMaximoDePagina}.");

    return Results.Ok(new { fecha, pagina, tamano, citas = citas.DelDia(fecha, pagina, tamano) });
});

app.MapGet("/citas/{id:int}", (int id, RepositorioCitas citas, ColaDeMensajes cola) =>
    citas.Buscar(id) is { } cita
        ? Results.Ok(new { cita, aviso = cola.EstadoDelAviso(id) })
        : Results.NotFound());

app.MapGet("/disponibilidad", (DateOnly fecha, RepositorioCitas citas, ILogger<Program> log) =>
{
    log.LogInformation("Calculando la disponibilidad del {Fecha} en la base de datos", fecha);
    return citas.HorasLibres(fecha);
}).CacheOutput(politica => politica.Expire(TimeSpan.FromMinutes(5)).SetVaryByQuery("fecha").Tag(EtiquetaAgenda));

app.MapGet("/salud", (ColaDeMensajes cola) => new
{
    estado = "ok",
    avisosPendientes = cola.Contar("pendiente"),
    avisosFallidos = cola.Contar("fallido")
});

app.Run();

public partial class Program;
