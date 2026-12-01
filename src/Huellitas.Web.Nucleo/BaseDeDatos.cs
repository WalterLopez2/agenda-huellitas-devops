using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Huellitas.Web.Nucleo;

public sealed class BaseDeDatos
{
    private const string FormatoFecha = "yyyy-MM-ddTHH:mm:ss";

    private const string Esquema = """
        PRAGMA journal_mode = WAL;

        CREATE TABLE IF NOT EXISTS citas (
            id              INTEGER PRIMARY KEY AUTOINCREMENT,
            dueno           TEXT    NOT NULL,
            telefono        TEXT    NOT NULL,
            mascota         TEXT    NOT NULL,
            tamano          TEXT    NOT NULL,
            servicio        TEXT    NOT NULL,
            inicio          TEXT    NOT NULL,
            fin             TEXT    NOT NULL,
            precio_centavos INTEGER NOT NULL
        );
        """;

    private readonly string _cadenaDeConexion;

    public BaseDeDatos(string cadenaDeConexion) => _cadenaDeConexion = cadenaDeConexion;

    public SqliteConnection Abrir()
    {
        var conexion = new SqliteConnection(_cadenaDeConexion);
        conexion.Open();
        Ejecutar(conexion, "PRAGMA busy_timeout = 5000;");
        return conexion;
    }

    public void CrearTablas()
    {
        using var conexion = Abrir();
        Ejecutar(conexion, Esquema);
    }

    public static string ATexto(DateTime fecha) => fecha.ToString(FormatoFecha, CultureInfo.InvariantCulture);

    public static DateTime AFecha(string texto) => DateTime.ParseExact(texto, FormatoFecha, CultureInfo.InvariantCulture);

    private static void Ejecutar(SqliteConnection conexion, string sql)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.ExecuteNonQuery();
    }
}
