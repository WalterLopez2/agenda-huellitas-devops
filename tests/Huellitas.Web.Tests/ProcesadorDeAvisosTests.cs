using Huellitas.Web.Nucleo;
using TelcoNet.Sms;

namespace Huellitas.Web.Tests;

[CollectionDefinition(Nombre, DisableParallelization = true)]
public sealed class ColeccionTelcoNet
{
    public const string Nombre = "TelcoNet";
}

[Collection(ColeccionTelcoNet.Nombre)]
public class ProcesadorDeAvisosTests : IDisposable
{
    private readonly BaseDeDatosTemporal _baseDeDatos = new();
    private readonly ColaDeMensajes _cola;
    private readonly ProcesadorDeAvisos _procesador;
    private readonly TimeSpan _latenciaOriginal = TelcoNetClient.Latencia;

    public ProcesadorDeAvisosTests()
    {
        TelcoNetClient.Latencia = TimeSpan.Zero;
        _cola = new ColaDeMensajes(_baseDeDatos.BaseDeDatos);
        _procesador = new ProcesadorDeAvisos(_cola);
        new RepositorioCitas(_baseDeDatos.BaseDeDatos).Agendar(BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 12, 9, 0, 0)));
    }

    public void Dispose()
    {
        TelcoNetClient.Latencia = _latenciaOriginal;
        Environment.SetEnvironmentVariable("TELCONET_CAIDO", null);
        _baseDeDatos.Dispose();
    }

    [Fact]
    public async Task Procesar_TelcoNetResponde_ElAvisoQuedaEnviado()
    {
        var mensaje = _cola.Tomar("worker-1", DateTime.Now.AddSeconds(1))!;

        var enviado = await _procesador.ProcesarAsync(mensaje);

        Assert.True(enviado);
        Assert.Equal("enviado", _cola.EstadoDelAviso(mensaje.CitaId));
    }

    [Fact]
    public async Task Procesar_TelcoNetCaido_ElAvisoVuelveAPendienteParaReintentar()
    {
        Environment.SetEnvironmentVariable("TELCONET_CAIDO", "1");
        var mensaje = _cola.Tomar("worker-1", DateTime.Now.AddSeconds(1))!;

        var enviado = await _procesador.ProcesarAsync(mensaje);

        Assert.False(enviado);
        Assert.Equal("pendiente", _cola.EstadoDelAviso(mensaje.CitaId));
    }
}
