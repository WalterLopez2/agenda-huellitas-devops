using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Huellitas.Web.Tests;

public class ObservabilidadTests : IDisposable
{
    private readonly BaseDeDatosTemporal _baseDeDatos = new();
    private readonly WebApplicationFactory<Program> _fabrica;
    private readonly HttpClient _cliente;

    public ObservabilidadTests()
    {
        _fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(web => web
            .UseSetting("ConnectionStrings:Huellitas", _baseDeDatos.CadenaDeConexion)
            .UseSetting("VERSION", "abc1234"));
        _cliente = _fabrica.CreateClient();
    }

    public void Dispose()
    {
        _cliente.Dispose();
        _fabrica.Dispose();
        _baseDeDatos.Dispose();
    }

    [Fact]
    public async Task SaludVivo_ProcesoEnPie_Responde200()
    {
        var respuesta = await _cliente.GetAsync("/salud/vivo");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    [Fact]
    public async Task Salud_ConBaseDeDatos_DiceQueVersionEstaCorriendo()
    {
        var salud = await _cliente.GetFromJsonAsync<JsonElement>("/salud");

        Assert.Equal("ok", salud.GetProperty("estado").GetString());
        Assert.Equal("abc1234", salud.GetProperty("version").GetString());
    }

    [Fact]
    public async Task CualquierPeticion_SinId_RecibeUnIdDeSolicitudNuevo()
    {
        var respuesta = await _cliente.GetAsync("/salud/vivo");

        Assert.True(respuesta.Headers.TryGetValues("X-Id-Solicitud", out var valores));
        Assert.False(string.IsNullOrWhiteSpace(valores.Single()));
    }

    [Fact]
    public async Task CualquierPeticion_ConId_DevuelveElMismoIdParaSeguirlaEnLosLogs()
    {
        var peticion = new HttpRequestMessage(HttpMethod.Get, "/salud/vivo");
        peticion.Headers.Add("X-Id-Solicitud", "prueba-42");

        var respuesta = await _cliente.SendAsync(peticion);

        Assert.Equal("prueba-42", respuesta.Headers.GetValues("X-Id-Solicitud").Single());
    }

    [Fact]
    public async Task Metricas_DespuesDeAgendar_CuentaCitasPeticionesYAvisos()
    {
        await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 12, 9, 0, 0)));
        await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 12, 11, 0, 0)));

        var metricas = await _cliente.GetFromJsonAsync<JsonElement>("/metricas");

        Assert.Equal(2, metricas.GetProperty("citasAgendadas").GetInt32());
        Assert.Equal(2, metricas.GetProperty("avisos").GetProperty("pendientes").GetInt32());
        Assert.True(metricas.GetProperty("peticiones").GetInt64() >= 2);
        Assert.Equal(0, metricas.GetProperty("errores5xx").GetInt64());
    }
}
