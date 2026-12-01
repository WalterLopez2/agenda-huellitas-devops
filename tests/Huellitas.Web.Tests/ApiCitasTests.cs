using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Huellitas.Web.Tests;

public class ApiCitasTests : IDisposable
{
    private static readonly DateTime MartesALas9 = new(2027, 1, 12, 9, 0, 0);

    private readonly BaseDeDatosTemporal _baseDeDatos = new();
    private readonly WebApplicationFactory<Program> _fabrica;
    private readonly HttpClient _cliente;

    public ApiCitasTests()
    {
        _fabrica = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(web => web.UseSetting("ConnectionStrings:Huellitas", _baseDeDatos.CadenaDeConexion));
        _cliente = _fabrica.CreateClient();
    }

    public void Dispose()
    {
        _cliente.Dispose();
        _fabrica.Dispose();
        _baseDeDatos.Dispose();
    }

    [Fact]
    public async Task Post_HorarioLibre_Responde201YElAvisoQuedaPendiente()
    {
        var respuesta = await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas9));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var detalle = await _cliente.GetFromJsonAsync<JsonElement>(respuesta.Headers.Location);
        Assert.Equal("pendiente", detalle.GetProperty("aviso").GetString());
    }

    [Fact]
    public async Task Post_HorarioOcupado_Responde409()
    {
        await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas9));

        var respuesta = await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas9.AddMinutes(30), "9999-0002"));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task Post_Domingo_Responde400()
    {
        var respuesta = await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 17, 10, 0, 0)));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Post_VeintePeticionesAlMismoHorarioALaVez_SoloUnaSeAgenda()
    {
        var respuestas = await Task.WhenAll(Enumerable.Range(1, 20).Select(i =>
            _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas9, $"9999-{i:0000}"))));

        Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task Salud_DespuesDeAgendar_CuentaLosAvisosPendientes()
    {
        await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas9));
        await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas9.AddHours(2)));

        var salud = await _cliente.GetFromJsonAsync<JsonElement>("/salud");

        Assert.Equal(2, salud.GetProperty("avisosPendientes").GetInt32());
    }
}
