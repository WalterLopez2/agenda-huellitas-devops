using Huellitas.Web.Nucleo;
using Huellitas.Web.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddSimpleConsole(opciones =>
{
    opciones.SingleLine = true;
    opciones.TimestampFormat = "HH:mm:ss ";
});

var baseDeDatos = new BaseDeDatos(builder.Configuration.GetConnectionString("Huellitas")!);
baseDeDatos.CrearTablas();
builder.Services.AddSingleton(baseDeDatos);
builder.Services.AddSingleton<ColaDeMensajes>();
builder.Services.AddSingleton<ProcesadorDeAvisos>();
builder.Services.AddHostedService<TrabajadorDeAvisos>();

builder.Build().Run();
