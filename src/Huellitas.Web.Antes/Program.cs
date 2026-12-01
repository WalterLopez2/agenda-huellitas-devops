using TelcoNet.Sms;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var citas = new List<Cita>();
var siguienteId = 1;

app.MapPost("/citas", async (SolicitudCita s) =>
{
    var duracion = s.Servicio == "BanoYCorte" ? 90 : 60;
    var fin = s.Inicio.AddMinutes(duracion);

    if (s.Inicio.DayOfWeek == DayOfWeek.Sunday || s.Inicio.Hour < 8 || fin > s.Inicio.Date.AddHours(17))
        return Results.BadRequest("Fuera del horario de atención (8:00 a 17:00, lunes a sábado).");

    if (citas.Any(c => s.Inicio < c.Fin && c.Inicio < fin))
        return Results.Conflict("Ese horario ya está ocupado.");

    decimal precio;
    if (s.Servicio == "BanoYCorte")
        precio = s.Tamano == "P" ? 250 : s.Tamano == "M" ? 320 : 420;
    else
        precio = s.Tamano == "P" ? 150 : s.Tamano == "M" ? 200 : 280;

    var cita = new Cita(siguienteId++, s.Dueno, s.Telefono, s.Mascota, s.Servicio, s.Inicio, fin, precio);
    citas.Add(cita);

    await TelcoNetClient.SendAsync("504" + s.Telefono.Replace("-", ""),
        $"Hola {s.Dueno}, la cita de {s.Mascota} es el {s.Inicio:dd/MM/yyyy HH:mm}. Total: L {precio:N2}");

    return Results.Ok(cita);
});

app.MapGet("/citas", () => citas);

app.MapGet("/disponibilidad", (DateOnly fecha) =>
{
    var libres = new List<string>();
    for (var hora = 8; hora < 17; hora++)
    {
        var inicio = fecha.ToDateTime(new TimeOnly(hora, 0));
        if (!citas.Any(c => inicio < c.Fin && c.Inicio < inicio.AddHours(1)))
            libres.Add($"{hora:00}:00");
    }
    return libres;
});

app.Run();

record SolicitudCita(string Dueno, string Telefono, string Mascota, string Tamano, string Servicio, DateTime Inicio);

record Cita(int Id, string Dueno, string Telefono, string Mascota, string Servicio, DateTime Inicio, DateTime Fin, decimal Precio);
