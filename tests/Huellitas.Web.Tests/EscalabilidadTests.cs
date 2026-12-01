using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Huellitas.Web.Nucleo;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Huellitas.Web.Tests;

public class EscalabilidadTests : IDisposable
{
    private static readonly DateTime MartesALas8 = new(2027, 1, 12, 8, 0, 0);

    private readonly BaseDeDatosTemporal _baseDeDatos = new();
    private readonly WebApplicationFactory<Program> _fabrica;
    private readonly HttpClient _cliente;

    public EscalabilidadTests()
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
    public async Task Disponibilidad_DespuesDeAgendar_LaCacheSeInvalidaYMuestraElCambio()
    {
        var antes = await _cliente.GetFromJsonAsync<string[]>("/disponibilidad?fecha=2027-01-12");

        await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas8));
        var despues = await _cliente.GetFromJsonAsync<string[]>("/disponibilidad?fecha=2027-01-12");

        Assert.Contains("08:00", antes!);
        Assert.DoesNotContain("08:00", despues!);
    }

    [Fact]
    public async Task Citas_DiaConNueveCitas_DevuelvePaginasDelTamanoPedido()
    {
        for (var hora = 0; hora < 9; hora++)
            await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(MartesALas8.AddHours(hora)));

        var pagina1 = await _cliente.GetFromJsonAsync<JsonElement>("/citas?fecha=2027-01-12&pagina=1&tamano=5");
        var pagina2 = await _cliente.GetFromJsonAsync<JsonElement>("/citas?fecha=2027-01-12&pagina=2&tamano=5");

        Assert.Equal(5, pagina1.GetProperty("citas").GetArrayLength());
        Assert.Equal(4, pagina2.GetProperty("citas").GetArrayLength());
    }

    [Fact]
    public async Task Citas_TamanoDePaginaExagerado_Responde400()
    {
        var respuesta = await _cliente.GetAsync("/citas?fecha=2027-01-12&tamano=5000");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("SELECT * FROM citas WHERE inicio >= '2027-01-12T00:00:00' AND inicio < '2027-01-13T00:00:00'", "ix_citas_inicio")]
    [InlineData("SELECT id FROM mensajes WHERE estado = 'pendiente' AND disponible_desde <= '2027-01-12T00:00:00'", "ix_mensajes_cola")]
    public void ConsultasFrecuentes_UsanUnIndiceEnVezDeRecorrerLaTabla(string consulta, string indice)
    {
        using var conexion = _baseDeDatos.BaseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "EXPLAIN QUERY PLAN " + consulta;

        using var lector = comando.ExecuteReader();
        var plan = new List<string>();
        while (lector.Read()) plan.Add(lector.GetString(3));

        Assert.Contains(plan, paso => paso.Contains($"INDEX {indice}"));
    }
}
