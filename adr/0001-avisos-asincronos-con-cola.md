# ADR 0001: Enviar los avisos por SMS con una cola y un worker

- **Estado:** Aceptada
- **Fecha:** 2026-11-30

## Contexto

Al agendar una cita, el API guarda la cita en una lista en memoria y, dentro de la misma petición,
manda el SMS de confirmación con TelcoNet. Medí con `herramientas/PruebaDeCarga`:

| Medición (20 citas a la vez) | Resultado |
|---|---|
| Respuesta promedio | **2.1 s** por cita |
| Citas por segundo | 9.3 |

Además encontré tres problemas que no son de velocidad:

1. **Si TelcoNet está caído, el API responde 500 pero la cita sí quedó guardada.** La recepcionista
   cree que falló, la vuelve a agendar y el horario aparece ocupado por ella misma.
2. **Las citas viven en la memoria del proceso.** Si el API se reinicia, se pierden todas. Y si se
   levantan dos instancias para atender más tráfico, cada una tiene su propia lista distinta.
3. El tiempo de respuesta del API depende de un proveedor externo que no controlamos.

El SMS no tiene que llegar en el mismo segundo: basta con que llegue. Lo que sí tiene que ser
inmediato es saber si la cita quedó agendada.

## Opciones consideradas

| Opción | A favor | En contra |
|---|---|---|
| **A. Dejarlo síncrono** y solo subir el timeout | No cambia nada | El usuario sigue esperando 2 s y el error 500 inconsistente sigue ahí |
| **B. `Task.Run` sin esperar** ("dispara y olvida") | Responde rápido con una línea de código | Si el proceso se reinicia, el SMS se pierde. Sin reintentos ni registro de qué se envió |
| **C. Monolito + cola persistente + worker** | La cita y el mensaje se guardan juntos en una transacción. El worker envía y reintenta a su ritmo | Un proceso más que correr. El SMS llega unos segundos después |
| **D. Microservicio de notificaciones + broker (RabbitMQ)** | Escala y se despliega por separado | Hay que instalar y operar un broker y otro servicio. Para un sistema de este tamaño, con una persona, es más infraestructura que problema |
| **E. Serverless** (función en la nube disparada por la cola) | Encaja muy bien con "procesar un mensaje"; se paga por uso | Exige cuenta en la nube y arranques en frío, y es más difícil de probar en local. Hoy no hay presupuesto ni necesidad |

## Decisión

Elegimos **C**: seguir con un monolito para el API y separar el envío de avisos con una
**cola persistente en la base de datos** y un **worker** en un proceso aparte.

- Las citas pasan de la memoria a **SQLite**, para que sobrevivan reinicios y el API no guarde estado.
- Al agendar, en **una sola transacción** se guarda la cita y un mensaje "pendiente" en la tabla
  `mensajes` (patrón outbox). El API responde de inmediato con `201 Created`.
- El worker toma los mensajes pendientes, llama a TelcoNet y los marca como enviados. Si falla,
  reintenta más tarde con espera creciente; después de 5 intentos lo marca como fallido.
- El procesamiento de un mensaje es una sola función. Si algún día conviene la opción E,
  esa función es la que se mueve a serverless.

## Consecuencias

**Positivas**
- El API ya no depende de la velocidad ni de la disponibilidad de TelcoNet.
- Si TelcoNet o el worker se caen, las citas se siguen agendando y los avisos esperan en la cola.
- El API no tiene estado propio, así que se pueden levantar varias instancias.

**Negativas y riesgos aceptados**
- **Consistencia eventual:** el dueño recibe el SMS unos segundos después de agendar.
- **Entrega al menos una vez:** si el worker se cae justo después de enviar y antes de marcar el
  mensaje, ese SMS podría enviarse dos veces. Lo aceptamos: un SMS repetido es menos grave que uno perdido.
- Hay que correr y vigilar un segundo proceso.
- SQLite sirve para un solo servidor. Si la tienda necesita varios servidores, habrá que pasar a una
  base de datos con red (por ejemplo PostgreSQL) y registrarlo en un ADR nuevo.
