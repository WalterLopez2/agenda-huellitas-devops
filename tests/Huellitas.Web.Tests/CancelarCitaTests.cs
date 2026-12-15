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

    [Fact]
    public async Task Delete_CitaCancelada_LaHoraVuelveAQuedarLibre()
    {
        // Arrange: agendo una cita a las 9:00
        var agendada = await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 12, 9, 0, 0)));
        var direccion = agendada.Headers.Location!.ToString();

        // Act: la cancelo y consulto las horas libres de ese día
        await _cliente.DeleteAsync(direccion);
        var horas = await _cliente.GetFromJsonAsync<string[]>("/disponibilidad?fecha=2027-01-12");

        // Assert: las 9:00 vuelven a estar disponibles
        Assert.Contains("09:00", horas!);
    }

    [Fact]
    public async Task Delete_CitaQueNoExiste_Responde404()
    {
        // Act: intento cancelar una cita que nunca se agendó
        var respuesta = await _cliente.DeleteAsync("/citas/999");

        // Assert: no se encuentra
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Delete_CitaYaCancelada_Responde404()
    {
        // Arrange: agendo una cita y la cancelo una vez
        var agendada = await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 12, 9, 0, 0)));
        var direccion = agendada.Headers.Location!.ToString();
        await _cliente.DeleteAsync(direccion);

        // Act: intento cancelarla otra vez
        var respuesta = await _cliente.DeleteAsync(direccion);

        // Assert: la segunda vez ya no existe
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Delete_CitaConAvisoPendiente_YaNoQuedaAvisoPorEnviar()
    {
        // Arrange: agendo una cita; su SMS queda pendiente en la cola
        var agendada = await _cliente.PostAsJsonAsync("/citas", BaseDeDatosTemporal.Solicitud(new DateTime(2027, 1, 12, 9, 0, 0)));
        var direccion = agendada.Headers.Location!.ToString();

        // Act: la cancelo antes de que el worker envíe el SMS
        await _cliente.DeleteAsync(direccion);
        var salud = await _cliente.GetFromJsonAsync<JsonElement>("/salud");

        // Assert: no queda ningún aviso pendiente de una cita cancelada
        Assert.Equal(0, salud.GetProperty("avisosPendientes").GetInt32());
    }
}
