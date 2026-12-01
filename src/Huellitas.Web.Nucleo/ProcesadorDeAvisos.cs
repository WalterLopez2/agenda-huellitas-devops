using TelcoNet.Sms;

namespace Huellitas.Web.Nucleo;

public sealed class ProcesadorDeAvisos
{
    private readonly ColaDeMensajes _cola;

    public ProcesadorDeAvisos(ColaDeMensajes cola) => _cola = cola;

    public async Task<bool> ProcesarAsync(Mensaje mensaje)
    {
        try
        {
            await TelcoNetClient.SendAsync("504" + mensaje.Telefono.Replace("-", ""), mensaje.Texto);
            _cola.MarcarEnviado(mensaje, DateTime.Now);
            return true;
        }
        catch (TelcoNetException error)
        {
            _cola.Reintentar(mensaje, error.Message, DateTime.Now);
            return false;
        }
    }
}
