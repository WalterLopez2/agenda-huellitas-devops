using System.Collections.Concurrent;
using Huellitas.Web.Nucleo;

namespace Huellitas.Web.Tests;

public class ColaDeMensajesTests : IDisposable
{
    private readonly BaseDeDatosTemporal _baseDeDatos = new();
    private readonly RepositorioCitas _citas;
    private readonly ColaDeMensajes _cola;

    public ColaDeMensajesTests()
    {
        _citas = new RepositorioCitas(_baseDeDatos.BaseDeDatos);
        _cola = new ColaDeMensajes(_baseDeDatos.BaseDeDatos);
    }

    public void Dispose() => _baseDeDatos.Dispose();

    private static DateTime EnUnRato => DateTime.Now.AddSeconds(1);

    private void AgendarCitas(int cantidad)
    {
        var lunes = new DateTime(2027, 1, 11, 8, 0, 0);
        for (var i = 0; i < cantidad; i++)
            _citas.Agendar(BaseDeDatosTemporal.Solicitud(lunes.AddDays(7 * (i / 9)).AddHours(i % 9)));
    }

    [Fact]
    public async Task Tomar_CuatroWorkersALaVez_NingunMensajeSeProcesaDosVeces()
    {
        AgendarCitas(30);
        var tomados = new ConcurrentBag<int>();

        await Task.WhenAll(Enumerable.Range(1, 4).Select(numero => Task.Run(() =>
        {
            while (_cola.Tomar($"worker-{numero}", EnUnRato) is { } mensaje)
                tomados.Add(mensaje.Id);
        })));

        Assert.Equal(30, tomados.Count);
        Assert.Equal(30, tomados.Distinct().Count());
    }

    [Fact]
    public void Reintentar_PrimerFallo_EsperaCincoSegundosAntesDeVolverAOfrecerlo()
    {
        AgendarCitas(1);
        var ahora = EnUnRato;
        var mensaje = _cola.Tomar("worker-1", ahora)!;

        _cola.Reintentar(mensaje, "TelcoNet no responde", ahora);

        Assert.Null(_cola.Tomar("worker-1", ahora.AddSeconds(4)));
        Assert.Equal(2, _cola.Tomar("worker-1", ahora.AddSeconds(5))!.Intentos);
    }

    [Fact]
    public void Reintentar_QuintoFallo_ElMensajeQuedaFallido()
    {
        AgendarCitas(1);
        var ahora = EnUnRato;

        for (var intento = 1; intento <= ColaDeMensajes.MaximoDeIntentos; intento++)
        {
            ahora = ahora.AddMinutes(5);
            var mensaje = _cola.Tomar("worker-1", ahora)!;
            _cola.Reintentar(mensaje, "TelcoNet no responde", ahora);
        }

        Assert.Equal(1, _cola.Contar("fallido"));
        Assert.Null(_cola.Tomar("worker-1", ahora.AddHours(1)));
    }

    [Fact]
    public void Tomar_MensajeDeUnWorkerQueSeCayo_OtroLoRecuperaDespuesDeUnMinuto()
    {
        AgendarCitas(1);
        var ahora = EnUnRato;
        _cola.Tomar("worker-que-se-cayo", ahora);

        Assert.Null(_cola.Tomar("worker-2", ahora.AddSeconds(30)));
        Assert.NotNull(_cola.Tomar("worker-2", ahora.AddMinutes(1)));
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 10)]
    [InlineData(4, 40)]
    public void EsperaAntesDeReintentar_CreceAlDoblePorIntento(int intentos, int segundos)
    {
        Assert.Equal(TimeSpan.FromSeconds(segundos), ColaDeMensajes.EsperaAntesDeReintentar(intentos));
    }
}
