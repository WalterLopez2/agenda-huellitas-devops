using Huellitas.Web.Nucleo;
using Microsoft.Data.Sqlite;

namespace Huellitas.Web.Tests;

public sealed class BaseDeDatosTemporal : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), $"huellitas-{Guid.NewGuid()}.db");

    public BaseDeDatosTemporal()
    {
        BaseDeDatos = new BaseDeDatos(CadenaDeConexion);
        BaseDeDatos.CrearTablas();
    }

    public string CadenaDeConexion => $"Data Source={_ruta}";

    public BaseDeDatos BaseDeDatos { get; }

    public static SolicitudCita Solicitud(DateTime inicio, string telefono = "9999-0001") =>
        new("Ana Reyes", telefono, "Firulais", "M", "Bano", inicio);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var archivo in new[] { _ruta, _ruta + "-wal", _ruta + "-shm" })
            File.Delete(archivo);
    }
}
