using Huellitas.Web.Nucleo;

var builder = WebApplication.CreateBuilder(args);

var baseDeDatos = new BaseDeDatos(builder.Configuration.GetConnectionString("Huellitas")!);
baseDeDatos.CrearTablas();
builder.Services.AddSingleton(baseDeDatos);
builder.Services.AddSingleton<RepositorioCitas>();
builder.Services.AddSingleton<ColaDeMensajes>();

var app = builder.Build();

app.MapPost("/citas", (SolicitudCita solicitud, RepositorioCitas citas) =>
{
    var error = ReglasAgenda.Validar(solicitud);
    if (error is not null) return Results.BadRequest(error);

    var cita = citas.Agendar(solicitud);
    if (cita is null) return Results.Conflict("Ese horario ya está ocupado.");

    return Results.Created($"/citas/{cita.Id}", cita);
});

app.MapGet("/citas", (RepositorioCitas citas) => citas.Todas());

app.MapGet("/citas/{id:int}", (int id, RepositorioCitas citas, ColaDeMensajes cola) =>
    citas.Buscar(id) is { } cita
        ? Results.Ok(new { cita, aviso = cola.EstadoDelAviso(id) })
        : Results.NotFound());

app.MapGet("/disponibilidad", (DateOnly fecha, RepositorioCitas citas) => citas.HorasLibres(fecha));

app.MapGet("/salud", (ColaDeMensajes cola) => new
{
    estado = "ok",
    avisosPendientes = cola.Contar("pendiente"),
    avisosFallidos = cola.Contar("fallido")
});

app.Run();

public partial class Program;
