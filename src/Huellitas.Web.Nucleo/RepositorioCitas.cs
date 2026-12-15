using Microsoft.Data.Sqlite;

namespace Huellitas.Web.Nucleo;

public sealed class RepositorioCitas
{
    private const string Columnas = "id, dueno, telefono, mascota, tamano, servicio, inicio, fin, precio_centavos";

    private readonly BaseDeDatos _baseDeDatos;

    public RepositorioCitas(BaseDeDatos baseDeDatos) => _baseDeDatos = baseDeDatos;

    public Cita? Agendar(SolicitudCita solicitud)
    {
        var fin = solicitud.Inicio + ReglasAgenda.Duracion(solicitud.Servicio);

        using var conexion = _baseDeDatos.Abrir();
        using var transaccion = conexion.BeginTransaction();

        if (HayCruce(conexion, solicitud.Inicio, fin)) return null;

        var precio = ReglasAgenda.Precio(solicitud.Servicio, solicitud.Tamano);
        using var insertar = conexion.CreateCommand();
        insertar.CommandText = """
            INSERT INTO citas (dueno, telefono, mascota, tamano, servicio, inicio, fin, precio_centavos)
            VALUES ($dueno, $telefono, $mascota, $tamano, $servicio, $inicio, $fin, $precio)
            RETURNING id;
            """;
        insertar.Parameters.AddWithValue("$dueno", solicitud.Dueno);
        insertar.Parameters.AddWithValue("$telefono", solicitud.Telefono);
        insertar.Parameters.AddWithValue("$mascota", solicitud.Mascota);
        insertar.Parameters.AddWithValue("$tamano", solicitud.Tamano);
        insertar.Parameters.AddWithValue("$servicio", solicitud.Servicio);
        insertar.Parameters.AddWithValue("$inicio", BaseDeDatos.ATexto(solicitud.Inicio));
        insertar.Parameters.AddWithValue("$fin", BaseDeDatos.ATexto(fin));
        insertar.Parameters.AddWithValue("$precio", (long)(precio * 100));
        var id = Convert.ToInt32(insertar.ExecuteScalar());

        var cita = new Cita(id, solicitud.Dueno, solicitud.Telefono, solicitud.Mascota, solicitud.Tamano,
            solicitud.Servicio, solicitud.Inicio, fin, precio);
        ColaDeMensajes.Encolar(conexion, cita);

        transaccion.Commit();
        return cita;
    }

    public bool Cancelar(int id)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var transaccion = conexion.BeginTransaction();

        using var marcarCita = conexion.CreateCommand();
        marcarCita.CommandText = "UPDATE citas SET cancelada_en = $ahora WHERE id = $id AND cancelada_en IS NULL;";
        marcarCita.Parameters.AddWithValue("$id", id);
        marcarCita.Parameters.AddWithValue("$ahora", BaseDeDatos.ATexto(DateTime.Now));
        if (marcarCita.ExecuteNonQuery() == 0) return false;

        using var cancelarAviso = conexion.CreateCommand();
        cancelarAviso.CommandText = "UPDATE mensajes SET estado = 'cancelado' WHERE cita_id = $id AND estado = 'pendiente';";
        cancelarAviso.Parameters.AddWithValue("$id", id);
        cancelarAviso.ExecuteNonQuery();

        transaccion.Commit();
        return true;
    }

    public Cita? Buscar(int id)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = $"SELECT {Columnas} FROM citas WHERE id = $id AND cancelada_en IS NULL;";
        comando.Parameters.AddWithValue("$id", id);
        return Leer(comando).SingleOrDefault();
    }

    public int Contar()
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT COUNT(*) FROM citas WHERE cancelada_en IS NULL;";
        return Convert.ToInt32(comando.ExecuteScalar());
    }

    public IReadOnlyList<Cita> DelDia(DateOnly fecha, int pagina, int tamano)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = $"""
            SELECT {Columnas} FROM citas
            WHERE inicio >= $desde AND inicio < $hasta AND cancelada_en IS NULL
            ORDER BY inicio
            LIMIT $tamano OFFSET $saltar;
            """;
        AgregarRangoDelDia(comando, fecha);
        comando.Parameters.AddWithValue("$tamano", tamano);
        comando.Parameters.AddWithValue("$saltar", (pagina - 1) * tamano);
        return Leer(comando);
    }

    public IReadOnlyList<string> HorasLibres(DateOnly fecha)
    {
        var citasDelDia = DelDia(fecha);
        var libres = new List<string>();
        for (var hora = 8; hora < 17; hora++)
        {
            var inicio = fecha.ToDateTime(new TimeOnly(hora, 0));
            if (!citasDelDia.Any(c => inicio < c.Fin && c.Inicio < inicio.AddHours(1)))
                libres.Add($"{hora:00}:00");
        }
        return libres;
    }

    private IReadOnlyList<Cita> DelDia(DateOnly fecha)
    {
        using var conexion = _baseDeDatos.Abrir();
        using var comando = conexion.CreateCommand();
        comando.CommandText = $"SELECT {Columnas} FROM citas WHERE inicio >= $desde AND inicio < $hasta AND cancelada_en IS NULL ORDER BY inicio;";
        AgregarRangoDelDia(comando, fecha);
        return Leer(comando);
    }

    private static void AgregarRangoDelDia(SqliteCommand comando, DateOnly fecha)
    {
        comando.Parameters.AddWithValue("$desde", BaseDeDatos.ATexto(fecha.ToDateTime(TimeOnly.MinValue)));
        comando.Parameters.AddWithValue("$hasta", BaseDeDatos.ATexto(fecha.AddDays(1).ToDateTime(TimeOnly.MinValue)));
    }

    private static bool HayCruce(SqliteConnection conexion, DateTime inicio, DateTime fin)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = """
            SELECT EXISTS (
                SELECT 1 FROM citas
                WHERE inicio >= $inicioDelDia AND inicio < $fin AND fin > $inicio AND cancelada_en IS NULL
            );
            """;
        comando.Parameters.AddWithValue("$inicioDelDia", BaseDeDatos.ATexto(inicio.Date));
        comando.Parameters.AddWithValue("$inicio", BaseDeDatos.ATexto(inicio));
        comando.Parameters.AddWithValue("$fin", BaseDeDatos.ATexto(fin));
        return Convert.ToInt64(comando.ExecuteScalar()) == 1;
    }

    private static List<Cita> Leer(SqliteCommand comando)
    {
        var citas = new List<Cita>();
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            citas.Add(new Cita(
                lector.GetInt32(0), lector.GetString(1), lector.GetString(2), lector.GetString(3),
                lector.GetString(4), lector.GetString(5),
                BaseDeDatos.AFecha(lector.GetString(6)), BaseDeDatos.AFecha(lector.GetString(7)),
                lector.GetInt64(8) / 100m));
        }
        return citas;
    }
}
