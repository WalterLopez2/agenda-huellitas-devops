using Huellitas.Web.Nucleo;
using TelcoNet.Sms;

var builder = WebApplication.CreateBuilder(args);

var baseDeDatos = new BaseDeDatos(builder.Configuration.GetConnectionString("Huellitas")!);
baseDeDatos.CrearTablas();
builder.Services.AddSingleton(baseDeDatos);
builder.Services.AddSingleton<RepositorioCitas>();

var app = builder.Build();

app.MapPost("/citas", async (SolicitudCita solicitud, RepositorioCitas citas) =>
{
    var error = ReglasAgenda.Validar(solicitud);
    if (error is not null) return Results.BadRequest(error);

    var cita = citas.Agendar(solicitud);
    if (cita is null) return Results.Conflict("Ese horario ya está ocupado.");

    await TelcoNetClient.SendAsync("504" + cita.Telefono.Replace("-", ""), ReglasAgenda.TextoConfirmacion(cita));

    return Results.Created($"/citas/{cita.Id}", cita);
});

app.MapGet("/citas", (RepositorioCitas citas) => citas.Todas());

app.MapGet("/disponibilidad", (DateOnly fecha, RepositorioCitas citas) => citas.HorasLibres(fecha));

app.Run();

public partial class Program;
