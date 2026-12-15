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
            precio_centavos INTEGER NOT NULL,
            cancelada_en    TEXT
        );

        CREATE TABLE IF NOT EXISTS mensajes (
            id               INTEGER PRIMARY KEY AUTOINCREMENT,
            cita_id          INTEGER NOT NULL REFERENCES citas (id),
            telefono         TEXT    NOT NULL,
            texto            TEXT    NOT NULL,
            estado           TEXT    NOT NULL DEFAULT 'pendiente',
            intentos         INTEGER NOT NULL DEFAULT 0,
            disponible_desde TEXT    NOT NULL,
            tomado_por       TEXT,
            tomado_en        TEXT,
            creado           TEXT    NOT NULL,
            enviado          TEXT,
            ultimo_error     TEXT
        );

        CREATE INDEX IF NOT EXISTS ix_citas_inicio ON citas (inicio);
        CREATE INDEX IF NOT EXISTS ix_mensajes_cola ON mensajes (estado, disponible_desde);
        CREATE INDEX IF NOT EXISTS ix_mensajes_cita ON mensajes (cita_id);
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
        AgregarColumnaCanceladaEnSiFalta(conexion);
        Ejecutar(conexion, "CREATE VIEW IF NOT EXISTS citas_activas AS SELECT * FROM citas WHERE cancelada_en IS NULL;");
    }

    private static void AgregarColumnaCanceladaEnSiFalta(SqliteConnection conexion)
    {
        using var consulta = conexion.CreateCommand();
        consulta.CommandText = "SELECT COUNT(*) FROM pragma_table_info('citas') WHERE name = 'cancelada_en';";
        if (Convert.ToInt32(consulta.ExecuteScalar()) == 0)
            Ejecutar(conexion, "ALTER TABLE citas ADD COLUMN cancelada_en TEXT;");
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
