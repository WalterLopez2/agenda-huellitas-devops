namespace Huellitas.Web.Api;

public sealed class Metricas
{
    private long _peticiones;
    private long _errores;

    public Metricas(string version) => Version = version;

    public string Version { get; }

    public DateTime ActivoDesde { get; } = DateTime.UtcNow;

    public long Peticiones => Interlocked.Read(ref _peticiones);

    public long Errores => Interlocked.Read(ref _errores);

    public void Registrar(int codigoDeEstado)
    {
        Interlocked.Increment(ref _peticiones);
        if (codigoDeEstado >= 500) Interlocked.Increment(ref _errores);
    }
}
