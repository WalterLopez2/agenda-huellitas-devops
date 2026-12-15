using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Huellitas.Web.Tests;

public class CancelarCitaTests : IDisposable
{
    private readonly BaseDeDatosTemporal _baseDeDatos = new();
    private readonly WebApplicationFactory<Program> _fabrica;
    private readonly HttpClient _cliente;

    public CancelarCitaTests()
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
    public async Task Delete_CitaExistente_Responde204()
    {
        // Arrange: agendo una cita y guardo su dirección (por ejemplo "/citas/1")
        var agendada = await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 12, 9, 0, 0)));
        var direccion = agendada.Headers.Location!.ToString();

        // Act: cancelo la cita
        var respuesta = await _cliente.DeleteAsync(direccion);

        // Assert: la cancelación se acepta sin contenido
        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
    }
}
