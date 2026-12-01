using System.Diagnostics;
using System.Net.Http.Json;

var url = args.Length > 0 ? args[0] : "http://localhost:5080";
var cantidad = args.Length > 1 ? int.Parse(args[1]) : 20;

using var http = new HttpClient { BaseAddress = new Uri(url), Timeout = TimeSpan.FromMinutes(5) };

var primerLunes = new DateTime(2028, 1, 3).AddDays(7 * Random.Shared.Next(0, 500));
var horarios = Horarios(primerLunes).Take(cantidad).ToList();

Console.WriteLine($"Enviando {cantidad} citas a la vez a {url} ...");
var reloj = Stopwatch.StartNew();

var resultados = await Task.WhenAll(horarios.Select(async (inicio, i) =>
{
    var medicion = Stopwatch.StartNew();
    try
    {
        var respuesta = await http.PostAsJsonAsync("/citas", new
        {
            dueno = $"Cliente {i + 1}",
            telefono = $"9999-{i + 1:0000}",
            mascota = $"Mascota {i + 1}",
            tamano = "M",
            servicio = "Bano",
            inicio
        });
        return (Estado: ((int)respuesta.StatusCode).ToString(), Milisegundos: medicion.ElapsedMilliseconds);
    }
    catch (HttpRequestException)
    {
        return (Estado: "sin respuesta", Milisegundos: medicion.ElapsedMilliseconds);
    }
}));

reloj.Stop();
var tiempos = resultados.Select(r => r.Milisegundos).Order().ToList();

Console.WriteLine($"Tiempo total:           {reloj.ElapsedMilliseconds} ms");
Console.WriteLine($"Respuesta promedio:     {tiempos.Average():0} ms");
Console.WriteLine($"Respuesta más lenta:    {tiempos[^1]} ms");
Console.WriteLine($"Citas por segundo:      {cantidad / reloj.Elapsed.TotalSeconds:0.0}");
foreach (var grupo in resultados.GroupBy(r => r.Estado))
    Console.WriteLine($"Respuestas {grupo.Key}:  {grupo.Count()}");

static IEnumerable<DateTime> Horarios(DateTime desde)
{
    for (var dia = desde; ; dia = dia.AddDays(1))
    {
        if (dia.DayOfWeek == DayOfWeek.Sunday) continue;
        for (var hora = 8; hora < 17; hora++)
            yield return dia.AddHours(hora);
    }
}
