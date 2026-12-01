using Huellitas.Web.Nucleo;

namespace Huellitas.Web.Worker;

public sealed class TrabajadorDeAvisos : BackgroundService
{
    private readonly ColaDeMensajes _cola;
    private readonly ProcesadorDeAvisos _procesador;
    private readonly ILogger<TrabajadorDeAvisos> _log;
    private readonly string _nombre = $"worker-{Environment.ProcessId}";

    public TrabajadorDeAvisos(ColaDeMensajes cola, ProcesadorDeAvisos procesador, ILogger<TrabajadorDeAvisos> log)
    {
        _cola = cola;
        _procesador = procesador;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        _log.LogInformation("{Trabajador} esperando avisos en la cola", _nombre);

        while (!detener.IsCancellationRequested)
        {
            var mensaje = _cola.Tomar(_nombre, DateTime.Now);
            if (mensaje is null)
            {
                await Task.Delay(TimeSpan.FromSeconds(1), detener);
                continue;
            }

            if (await _procesador.ProcesarAsync(mensaje))
                _log.LogInformation("{Trabajador} envió el aviso de la cita {Cita} (intento {Intento})", _nombre, mensaje.CitaId, mensaje.Intentos);
            else
                _log.LogWarning("{Trabajador} no pudo enviar el aviso de la cita {Cita} (intento {Intento}); se reintentará", _nombre, mensaje.CitaId, mensaje.Intentos);
        }
    }
}
