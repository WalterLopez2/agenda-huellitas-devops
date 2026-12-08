# Agenda Huellitas · DevOps

Agenda web para citas de baño y peluquería de la tienda de mascotas Huellitas, ahora con contenedores,
pipeline de CI/CD, pruebas de punta a punta, observabilidad y despliegue automático en Render.

| | Antes | Después |
|---|---|---|
| Correr el sistema | SDK de .NET y cuatro terminales con `dotnet run` | `docker compose up --build` |
| Pipeline | Compila y corre las pruebas unitarias | Pruebas → imagen + E2E → despliegue → revisión de producción |
| Pruebas de la página | Manuales | Playwright con un navegador real (`e2e/`) |
| Despliegue | No había | Render, solo si todo el pipeline pasó |
| ¿Qué versión corre? | No se sabe | `/salud` devuelve el commit |
| Logs | Texto, sin forma de seguir una petición | JSON con `X-Id-Solicitud` en cada petición |
| Métricas | Avisos pendientes en `/salud` | `/metricas`: peticiones, errores 5xx, citas y avisos |
| Dependencias | Se actualizan a mano | Dependabot revisa cada semana |

## El ciclo DevOps en este repositorio

| Etapa | Dónde vive |
|---|---|
| **Planear** | Decisiones en `adr/` |
| **Programar** | Una rama por cambio, fusionada a `main` |
| **Construir** | `Dockerfile`: una imagen con el API y el worker |
| **Probar** | `tests/` (unitarias e integración) y `e2e/` (Playwright) |
| **Liberar y desplegar** | `.github/workflows/ci-cd.yml` llama al deploy hook de Render |
| **Operar** | `docker compose` en local; Render en la nube |
| **Monitorear** | `/salud/vivo`, `/salud`, `/metricas` y logs JSON |
| **Retroalimentar** | Un pipeline en rojo bloquea el despliegue; Dependabot abre PRs con actualizaciones |

## Pipeline

```mermaid
flowchart LR
    push["push o PR<br/>a main"] --> uno["1. Compilar y<br/>pruebas unitarias"]
    uno --> dos["2. Imagen Docker +<br/>docker compose +<br/>E2E con Playwright"]
    dos -- "solo en main" --> tres["3. Deploy hook<br/>de Render"]
    tres --> cuatro["Esperar a que /salud<br/>muestre el commit"]
    cuatro --> cinco["Pruebas de humo<br/>contra la URL pública"]
```

Si una etapa falla, las siguientes no corren y nada llega a producción.

## Cómo correrlo

Sin Docker, desde la carpeta del repositorio (dos terminales):

```bash
dotnet run --project src/Huellitas.Web.Api
```

```bash
dotnet run --project src/Huellitas.Web.Worker
```

Con Docker, API y worker en contenedores separados en http://localhost:8080:

```bash
docker compose up --build
```

Pruebas unitarias y de integración:

```bash
dotnet test
```

Pruebas E2E (Playwright levanta el API si no está corriendo):

```bash
cd e2e
npm ci
npx playwright install chromium
npx playwright test
```

## Observabilidad

| Endpoint | Para qué |
|---|---|
| `/salud/vivo` | ¿El proceso está en pie? (Render lo usa como health check) |
| `/salud` | ¿Responde la base de datos? ¿Qué commit está corriendo? 503 si la base falla |
| `/metricas` | Peticiones, errores 5xx, citas agendadas y avisos pendientes, enviados y fallidos |
| `X-Id-Solicitud` | Encabezado en cada respuesta; aparece en el log de esa petición |

## Despliegue en Render

Configuración de una sola vez:

1. En Render: **New → Web Service**, conectar este repositorio, runtime **Docker**, plan **Free**.
2. Variable de entorno `MODO=todo` y *Health Check Path* `/salud/vivo`.
3. En *Settings → Build & Deploy*: **Auto-Deploy: Off** y copiar el **Deploy Hook**.
4. En GitHub, *Settings → Secrets and variables → Actions*:
   - secreto `RENDER_DEPLOY_HOOK` con el deploy hook;
   - variable `URL_PRODUCCION` con la URL del servicio (`https://...onrender.com`).
5. En GitHub, *Settings → Branches*: proteger `main` exigiendo que pase el pipeline.

Mientras el secreto o la variable no existan, el pipeline termina en verde sin desplegar y deja un aviso.

## Decisiones de arquitectura

- [ADR 0001: Enviar los avisos con una cola y un worker](adr/0001-avisos-asincronos-con-cola.md)
- [ADR 0002: Qué palancas de escalabilidad usar ahora y cuáles dejar para después](adr/0002-palancas-de-escalabilidad.md)
- [ADR 0003: Empaquetar en contenedores y desplegar en Render desde el pipeline](adr/0003-contenedores-y-despliegue-en-render.md)

## Historia del repositorio

Las ramas anteriores a `feature/contenedores` construyeron la agenda web (cola de avisos,
escalabilidad y página). Las de DevOps:

| Rama | Qué cambia |
|---|---|
| `feature/contenedores` | Dockerfile, `docker compose` y el script de arranque |
| `feature/observabilidad` | Salud, versión, id de solicitud, logs JSON y métricas |
| `test/e2e` | Pruebas de punta a punta con Playwright |
| `ci/pipeline-completo` | Pipeline de CI/CD y Dependabot |
| `docs/adr-0003` | ADR 0003 y este README |
