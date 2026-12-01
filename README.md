# Agenda web Huellitas

Aplicación web para agendar citas de baño y peluquería en la tienda de mascotas Huellitas.
Al agendar, el dueño recibe un SMS de confirmación por medio de TelcoNet.

El repositorio tiene las dos versiones:

| | Antes (`src/Huellitas.Web.Antes`) | Después |
|---|---|---|
| Piezas | Un solo proceso | Página web + API + base de datos + cola + worker |
| Dónde viven las citas | Lista en memoria | SQLite (`huellitas.db`) |
| SMS | Dentro de la petición: el usuario espera 2 s | En una cola: lo envía un worker aparte |
| Si TelcoNet se cae | Responde 500, pero la cita sí se guardó | Responde 201; el aviso se reintenta solo |
| Listar citas | Devuelve toda la tabla | Por fecha y paginado |
| Disponibilidad | Se calcula en cada consulta | Caché de 5 min que se invalida al agendar |

## Anatomía

**Antes**

```mermaid
flowchart LR
    cliente["Cliente HTTP"] -- "POST /citas<br/>(espera 2 s)" --> api["API<br/>un solo proceso<br/>citas en memoria"]
    api -- "SMS dentro<br/>de la petición" --> telconet["TelcoNet"]
```

**Después**

```mermaid
flowchart LR
    navegador["Navegador<br/>index.html + JavaScript"] -- "HTTP / JSON" --> api["API ASP.NET Core<br/>sin estado + caché"]
    api -- "una transacción:<br/>cita + mensaje" --> db[("SQLite<br/>citas · mensajes")]
    worker1["Worker 1"] -- "toma mensajes" --> db
    worker2["Worker 2"] -- "toma mensajes" --> db
    worker1 -- "SMS" --> telconet["TelcoNet"]
    worker2 -- "SMS" --> telconet
```

| Proyecto | Qué hace |
|---|---|
| `src/Huellitas.Web.Api` | API y página web (`wwwroot/index.html`), puerto 5080 |
| `src/Huellitas.Web.Worker` | Toma los mensajes de la cola y envía los SMS |
| `src/Huellitas.Web.Nucleo` | Reglas de la agenda, acceso a SQLite y la cola de mensajes |
| `src/TelcoNet.Sms` | Simulación del SDK del proveedor de SMS (tarda 2 s por mensaje) |
| `herramientas/PruebaDeCarga` | Envía N citas a la vez y mide los tiempos |

## Cómo correrlo

Cada comando en una terminal distinta, desde la carpeta del repositorio:

```bash
dotnet run --project src/Huellitas.Web.Api
```

```bash
dotnet run --project src/Huellitas.Web.Worker
```

Abrir http://localhost:5080 para usar la página. Las pruebas:

```bash
dotnet test
```

### Demostraciones

Medir la versión anterior (puerto 5070) y la nueva (puerto 5080):

```bash
dotnet run --project src/Huellitas.Web.Antes
```

```bash
dotnet run --project herramientas/PruebaDeCarga -- http://localhost:5070 20
```

```bash
dotnet run --project herramientas/PruebaDeCarga -- http://localhost:5080 20
```

**Desacoplar en el tiempo:** con el worker apagado, agendar sigue funcionando y los avisos se
acumulan en http://localhost:5080/salud. Al encender el worker, la cola se vacía.

**Escalar los workers:** abrir un segundo worker en otra terminal; cada uno toma mensajes distintos
y la cola se vacía en la mitad del tiempo.

**TelcoNet caído** (PowerShell):

```bash
$env:TELCONET_CAIDO = "1"; dotnet run --project src/Huellitas.Web.Worker
```

El API sigue respondiendo 201 y el worker reintenta a los 5, 10, 20 y 40 segundos.

## Mediciones

20 citas enviadas al mismo tiempo con `herramientas/PruebaDeCarga`:

| | Antes | Después |
|---|---|---|
| Respuesta promedio | 2,119 ms | 126 – 334 ms |
| Respuesta más lenta | 2,144 ms | 215 – 1,031 ms |
| Con TelcoNet caído | 500 (y la cita queda guardada) | 201 |

El análisis de estos números y el siguiente cuello de botella están en el ADR 0002.

## Decisiones de arquitectura

- [ADR 0001: Enviar los avisos con una cola y un worker](adr/0001-avisos-asincronos-con-cola.md)
- [ADR 0002: Qué palancas de escalabilidad usar ahora y cuáles dejar para después](adr/0002-palancas-de-escalabilidad.md)

## Historia del repositorio

| Rama | Qué cambia |
|---|---|
| `adr/0001-avisos-con-cola` | La decisión, escrita antes de programarla |
| `feature/estado-en-base-de-datos` | Las citas pasan de la memoria a SQLite |
| `feature/cola-de-avisos` | Cola persistente (outbox), worker, reintentos y pruebas |
| `feature/escalabilidad` | Índices, paginación y caché con invalidación |
| `feature/frontend` | Página web para la recepcionista |
| `docs/adr-0002` | ADR 0002, este README y CI |
