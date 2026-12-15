using System.Diagnostics;
using Huellitas.Web.Api;
using Huellitas.Web.Nucleo;
using Microsoft.AspNetCore.OutputCaching;

const int TamanoMaximoDePagina = 100;
const string EtiquetaAgenda = "agenda";
const string EncabezadoIdSolicitud = "X-Id-Solicitud";

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(opciones => opciones.IncludeScopes = true);
}

var version = builder.Configuration["RENDER_GIT_COMMIT"] ?? builder.Configuration["VERSION"] ?? "local";
var baseDeDatos = new BaseDeDatos(builder.Configuration.GetConnectionString("Huellitas")!);
baseDeDatos.CrearTablas();
builder.Services.AddSingleton(baseDeDatos);
builder.Services.AddSingleton<RepositorioCitas>();
builder.Services.AddSingleton<ColaDeMensajes>();
builder.Services.AddSingleton(new Metricas(version));
builder.Services.AddOutputCache();

var app = builder.Build();

app.Use(async (contexto, siguiente) =>
{
    var log = contexto.RequestServices.GetRequiredService<ILogger<Program>>();
    var metricas = contexto.RequestServices.GetRequiredService<Metricas>();
    var id = contexto.Request.Headers[EncabezadoIdSolicitud].FirstOrDefault() ?? Guid.NewGuid().ToString("N")[..12];
    contexto.Response.Headers[EncabezadoIdSolicitud] = id;

    using var alcance = log.BeginScope(new Dictionary<string, object> { ["IdSolicitud"] = id });
    var reloj = Stopwatch.StartNew();
    try
    {
        await siguiente(contexto);
    }
    finally
    {
        metricas.Registrar(contexto.Response.StatusCode);
        log.LogInformation("{Metodo} {Ruta} respondió {Estado} en {Milisegundos} ms",
            contexto.Request.Method, contexto.Request.Path, contexto.Response.StatusCode, reloj.ElapsedMilliseconds);
    }
});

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

app.MapDelete("/citas/{id:int}", async (int id, RepositorioCitas citas, IOutputCacheStore cache, CancellationToken cancelar) =>
{
    if (!citas.Cancelar(id)) return Results.NotFound();

    await cache.EvictByTagAsync(EtiquetaAgenda, cancelar);
    return Results.NoContent();
});

app.MapGet("/disponibilidad", (DateOnly fecha, RepositorioCitas citas, ILogger<Program> log) =>
{
    log.LogInformation("Calculando la disponibilidad del {Fecha} en la base de datos", fecha);
    return citas.HorasLibres(fecha);
}).CacheOutput(politica => politica.Expire(TimeSpan.FromMinutes(5)).SetVaryByQuery("fecha").Tag(EtiquetaAgenda));

app.MapGet("/salud/vivo", () => Results.Ok("vivo"));

app.MapGet("/salud", (ColaDeMensajes cola, Metricas metricas, ILogger<Program> log) =>
{
    try
    {
        return Results.Ok(new
        {
            estado = "ok",
            version = metricas.Version,
            activoDesde = metricas.ActivoDesde,
            avisosPendientes = cola.Contar("pendiente"),
            avisosFallidos = cola.Contar("fallido")
        });
    }
    catch (Exception error)
    {
        log.LogError(error, "La base de datos no responde");
        return Results.Json(new { estado = "sin base de datos", version = metricas.Version }, statusCode: 503);
    }
});

app.MapGet("/metricas", (Metricas metricas, RepositorioCitas citas, ColaDeMensajes cola) => new
{
    version = metricas.Version,
    segundosActivo = (int)(DateTime.UtcNow - metricas.ActivoDesde).TotalSeconds,
    peticiones = metricas.Peticiones,
    errores5xx = metricas.Errores,
    citasAgendadas = citas.Contar(),
    avisos = new
    {
        pendientes = cola.Contar("pendiente"),
        enviados = cola.Contar("enviado"),
        fallidos = cola.Contar("fallido")
    }
});

app.Run();

public partial class Program;
