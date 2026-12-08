# ADR 0003: Empaquetar en contenedores y desplegar en Render desde el pipeline

- **Estado:** Aceptada
- **Fecha:** 2026-12-07

## Contexto

Después de los ADR 0001 y 0002 la agenda funciona bien, pero solo en mi computadora:

- Para correrla hacen falta el SDK de .NET 10 y cuatro terminales con `dotnet run`.
- La base de datos se busca en `../../huellitas.db`, una ruta que depende de dónde se ejecuta.
- El pipeline solo compila y corre las pruebas unitarias. Nadie prueba la página como la usa la
  recepcionista, y nada llega a un servidor público.
- Si algo falla en producción no hay forma de saber qué versión está corriendo ni de seguir una petición en los logs.

## Opciones consideradas para el cloud

| Opción | A favor | En contra |
|---|---|---|
| **IaaS**: una máquina virtual (Azure VM, AWS EC2) | Control total del servidor | Hay que instalar, parchar y vigilar el sistema operativo. No tiene plan gratuito permanente |
| **PaaS con contenedores**: Render, Azure App Service, Google Cloud Run | Corre mi imagen tal cual, con HTTPS, logs y despliegues incluidos. Render tiene plan gratuito | En el plan gratuito el servicio se duerme tras 15 minutos sin uso y el disco no es persistente |
| **Kubernetes** (AKS, EKS, GKE) | Escala y se recupera solo | Para un API y un worker es mucha más complejidad y costo que problema |
| **Serverless** (funciones) | Se paga por uso | El API con SQLite no encaja; solo el procesador de avisos encajaría (ADR 0001) |

## Decisión

1. **Una sola imagen Docker** con el API y el worker. La variable `MODO` decide qué arranca:
   `api`, `worker` o `todo`.
2. **En local y en el pipeline**, `docker compose` levanta el API y el worker en **contenedores
   separados** que comparten el volumen de la base de datos.
3. **En la nube**, un Web Service de **Render** (PaaS) con el plan gratuito y `MODO=todo`: el API y el
   worker corren en el mismo contenedor, porque en Render los workers de fondo no son gratuitos y la
   cola en SQLite necesita que ambos vean el mismo disco.
4. **Solo el pipeline despliega.** En Render el auto-deploy está apagado. GitHub Actions llama al
   *deploy hook* únicamente si pasaron la compilación, las pruebas, la imagen y las pruebas E2E.
   Después espera a que `/salud` muestre el commit nuevo y corre las pruebas de humo contra la URL pública.

## Consecuencias

**Positivas**
- Se acaba el "en mi computadora sí funciona": la misma imagen corre en mi máquina, en el pipeline y en Render.
- Nada llega a producción sin pasar por las pruebas.
- `/salud` dice qué commit está corriendo y cada log lleva un id de solicitud.
- Volver atrás es un `git revert` que el pipeline despliega, o el botón *Rollback* de Render.

**Negativas y riesgos aceptados**
- **Disco efímero:** en el plan gratuito las citas se borran cada vez que Render reinicia o despliega.
  Sirve para la práctica, no para la tienda real. La señal para cambiar es la misma del ADR 0002:
  pasar a PostgreSQL y separar el worker en su propio servicio.
- **Arranque en frío:** después de 15 minutos sin visitas, la primera petición tarda cerca de un minuto.
- **Dos procesos en un contenedor:** si el worker se cae, el API sigue respondiendo y la cola crece.
  Se nota en `/metricas` (avisos pendientes), pero no reinicia al worker solo.
- **Render construye su propia imagen** desde el mismo commit y el mismo Dockerfile, no la imagen exacta
  que probó el pipeline. El siguiente paso es publicar la imagen en un registro (GHCR) y desplegar esa.
