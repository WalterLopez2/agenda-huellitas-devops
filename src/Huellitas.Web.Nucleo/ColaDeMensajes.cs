using Microsoft.Data.Sqlite;

namespace Huellitas.Web.Nucleo;

public sealed record Mensaje(int Id, int CitaId, string Telefono, string Texto, int Intentos);

public sealed class ColaDeMensajes
{
    public const int MaximoDeIntentos = 5;

    private static readonly TimeSpan TiempoParaRecuperar = TimeSpan.FromMinutes(1);

    private readonly BaseDeDatos _baseDeDatos;

    public ColaDeMensajes(BaseDeDatos baseDeDatos) => _baseDeDatos = baseDeDatos;

    public static void Encolar(SqliteConnection conexion, Cita cita)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            INSERT INTO mensajes (cita_id, telefono, texto, disponible_desde, creado)
            VALUES ($cita, $telefono, $texto, $ahora, $ahora);
            """;
        comando.Parameters.AddWithValue("$cita", cita.Id);
        comando.Parameters.AddWithValue("$telefono", cita.Telefono);
        comando.Parameters.AddWithValue("$texto", ReglasAgenda.TextoConfirmacion(cita));
        comando.Parameters.AddWithValue("$ahora", BaseDeDatos.ATexto(DateTime.Now));
        comando.ExecuteNonQuery();
    }

    public Mensaje? Tomar(string trabajador, DateTime ahora)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            UPDATE mensajes
            SET estado = 'procesando', tomado_por = $trabajador, tomado_en = $ahora, intentos = intentos + 1
            WHERE id = (
                SELECT id FROM mensajes
                WHERE (estado = 'pendiente' AND disponible_desde <= $ahora)
                   OR (estado = 'procesando' AND tomado_en <= $abandonado)
                ORDER BY id
                LIMIT 1)
            RETURNING id, cita_id, telefono, texto, intentos;
            """;
        comando.Parameters.AddWithValue("$trabajador", trabajador);
        comando.Parameters.AddWithValue("$ahora", BaseDeDatos.ATexto(ahora));
        comando.Parameters.AddWithValue("$abandonado", BaseDeDatos.ATexto(ahora - TiempoParaRecuperar));

        using var lector = comando.ExecuteReader();
        if (!lector.Read()) return null;
        return new Mensaje(lector.GetInt32(0), lector.GetInt32(1), lector.GetString(2), lector.GetString(3), lector.GetInt32(4));
    }

    public void MarcarEnviado(Mensaje mensaje, DateTime ahora) =>
        Actualizar("UPDATE mensajes SET estado = 'enviado', enviado = $ahora WHERE id = $id;", mensaje.Id, ahora, null);

    public void Reintentar(Mensaje mensaje, string error, DateTime ahora)
    {
        if (mensaje.Intentos >= MaximoDeIntentos)
        {
            Actualizar("UPDATE mensajes SET estado = 'fallido', ultimo_error = $error WHERE id = $id;", mensaje.Id, ahora, error);
            return;
        }

        Actualizar("""
            UPDATE mensajes SET estado = 'pendiente', disponible_desde = $ahora, ultimo_error = $error
            WHERE id = $id;
            """, mensaje.Id, ahora + EsperaAntesDeReintentar(mensaje.Intentos), error);
    }

    public static TimeSpan EsperaAntesDeReintentar(int intentos) =>
        TimeSpan.FromSeconds(5 * Math.Pow(2, intentos - 1));

    public int Contar(string estado)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT COUNT(*) FROM mensajes WHERE estado = $estado;";
        comando.Parameters.AddWithValue("$estado", estado);
        return Convert.ToInt32(comando.ExecuteScalar());
    }

    public string? EstadoDelAviso(int citaId)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT estado FROM mensajes WHERE cita_id = $cita;";
        comando.Parameters.AddWithValue("$cita", citaId);
        return comando.ExecuteScalar() as string;
    }

    private void Actualizar(string sql, int id, DateTime fecha, string? error)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.Parameters.AddWithValue("$id", id);
        comando.Parameters.AddWithValue("$ahora", BaseDeDatos.ATexto(fecha));
        comando.Parameters.AddWithValue("$error", (object?)error ?? DBNull.Value);
        comando.ExecuteNonQuery();
    }
}
