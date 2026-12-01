using System.Globalization;

namespace Huellitas.Web.Nucleo;

public sealed record SolicitudCita(string Dueno, string Telefono, string Mascota, string Tamano, string Servicio, DateTime Inicio);

public sealed record Cita(int Id, string Dueno, string Telefono, string Mascota, string Tamano, string Servicio,
    DateTime Inicio, DateTime Fin, decimal Precio);

public static class ReglasAgenda
{
    private static readonly TimeSpan Apertura = TimeSpan.FromHours(8);
    private static readonly TimeSpan Cierre = TimeSpan.FromHours(17);

    private static readonly Dictionary<(string Servicio, string Tamano), decimal> Precios = new()
    {
        [("Bano", "P")] = 150m,
        [("Bano", "M")] = 200m,
        [("Bano", "G")] = 280m,
        [("BanoYCorte", "P")] = 250m,
        [("BanoYCorte", "M")] = 320m,
        [("BanoYCorte", "G")] = 420m
    };

    public static TimeSpan Duracion(string servicio) =>
        servicio == "BanoYCorte" ? TimeSpan.FromMinutes(90) : TimeSpan.FromMinutes(60);

    public static decimal Precio(string servicio, string tamano) => Precios[(servicio, tamano)];

    public static string? Validar(SolicitudCita solicitud)
    {
        if (!Precios.ContainsKey((solicitud.Servicio, solicitud.Tamano)))
            return "Servicio o tamaño no válido.";

        var fin = solicitud.Inicio + Duracion(solicitud.Servicio);
        if (solicitud.Inicio.DayOfWeek == DayOfWeek.Sunday || solicitud.Inicio.TimeOfDay < Apertura || fin > solicitud.Inicio.Date + Cierre)
            return "Fuera del horario de atención (8:00 a 17:00, lunes a sábado).";

        return null;
    }

    public static string TextoConfirmacion(Cita cita) =>
        $"Hola {cita.Dueno}, la cita de {cita.Mascota} es el " +
        $"{cita.Inicio.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)}. " +
        $"Total: L {cita.Precio.ToString("N2", CultureInfo.InvariantCulture)}";
}
