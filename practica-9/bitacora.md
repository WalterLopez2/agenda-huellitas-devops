# Bitácora · Práctica 9 · Sesión agéntica documentada

**Feature:** cancelar una cita en la agenda web de Huellitas (`DELETE /citas/{id}`).
**Rama:** `feature/practica-9`.
**Asistente:** Claude, usado como agente en la aplicación de escritorio: leyó el repositorio, editó
archivos y corrió `dotnet build` y `dotnet test` por su cuenta.

## Quién hizo qué

| Paso | Commit | Quién |
|---|---|---|
| Reglas del repositorio (`CLAUDE.md`) | `72a7a84` | Borrador de la IA; yo lo revisé y lo acepté |
| Estructura del archivo de pruebas y primer test (`Delete_CitaExistente_Responde204`) | `801067b` | La IA lo aplicó siguiendo mi decisión de usar `DELETE` y responder 204 |
| Cuatro tests más | `6d47445` | Escritos por la IA a pedido mío a partir de mis decisiones (declarado en el commit) |
| Implementación de la propuesta 1 (borrado físico) | `propuesta-1-borrado-fisico.diff` | IA; descartada |
| Implementación de la propuesta 2 (borrado lógico) | `2df9ab2` | IA; elegida por mí |

## Contexto que le di al agente

`CLAUDE.md` en la raíz con los comandos, dónde va cada cosa, las convenciones del proyecto y los
límites. Los dos más importantes para esta tarea:

- Nunca borrar, comentar ni saltar una prueba para hacerla pasar.
- No agregar paquetes NuGet ni npm sin que se pidan.

## Las pruebas como contrato

Los cinco tests se escribieron y se subieron **en rojo antes de la implementación** (commits
`801067b` y `6d47445`). Al correrlos, el API respondía `405 Method Not Allowed` porque el endpoint
no existía.

| Test | Qué fija |
|---|---|
| `Delete_CitaExistente_Responde204` | Cancelar responde 204 |
| `Delete_CitaCancelada_LaHoraVuelveAQuedarLibre` | La hora vuelve a aparecer en `/disponibilidad` |
| `Delete_CitaQueNoExiste_Responde404` | Cancelar algo que no existe responde 404 |
| `Delete_CitaYaCancelada_Responde404` | La segunda cancelación responde 404 |
| `Delete_CitaConAvisoPendiente_YaNoQuedaAvisoPorEnviar` | El SMS pendiente ya no se envía |

## Prompts y propuestas

### Prompt 1

> Implementa cancelar cita sin tocar los tests, que pasen todos

**Propuesta 1 · borrado físico** (`propuesta-1-borrado-fisico.diff`, 27 líneas en 2 archivos)

- `RepositorioCitas.Cancelar(id)`: en una transacción borra los mensajes de la cita y la cita.
- `DELETE /citas/{id}`: 404 si no existe; si existía, invalida la caché de disponibilidad y responde 204.
- Resultado: 29 de 29 pruebas en verde, sin tocar los tests.
- Riesgos que la propia IA señaló al entregarla: se pierde el historial de cancelaciones, también
  se borran los SMS ya enviados, no evita la carrera con el worker si el SMS se está enviando en ese
  momento, y cualquiera que conozca el número de una cita puede cancelarla.

### Prompt 2

> Sí, dame otra

**Propuesta 2 · borrado lógico** (`propuesta-2-borrado-logico.diff`, 44 líneas en 3 archivos)

- Columna nueva `cancelada_en` en `citas`; al arrancar, si la base es vieja, se agrega sola.
- `Cancelar(id)` marca la fecha de cancelación y pasa a `cancelado` solo el SMS pendiente.
- Todas las consultas de citas filtran `cancelada_en IS NULL`.
- Resultado: 29 de 29 pruebas en verde. La IA comprobó la migración con una base creada sin la
  columna nueva.

## Decisión

Me quedé con la **propuesta 2** (commit `2df9ab2`).

### Prompt 3 · corrección pedida en la revisión

> Centraliza el filtro `cancelada_en IS NULL` en un solo lugar para no depender de acordarse en cada consulta.

**Corrección de la IA:** una vista `citas_activas` en la base de datos. Las cinco lecturas de citas
pasaron a usar la vista; solo el `UPDATE` que cancela sigue usando la tabla. Resultado: 29 de 29
pruebas en verde, y la consulta por fecha sigue usando el índice `ix_citas_inicio`.

## Mis críticas al diff

Las decisiones de cada crítica son mías: las tomé al revisar los diffs. La IA me ayudó a redactarlas.

### Crítica 1 · Rechacé la propuesta 1 aunque era más corta

**Qué vi:** la propuesta 1 resolvía la tarea con 27 líneas, pero cancelar era **borrar** la cita y
todos sus mensajes, incluidos los SMS que ya se habían enviado.

**Decisión: rechazada.** Más corto no es mejor si se pierde información del negocio. Con esa versión
la tienda no podría saber cuántas citas se cancelan, y desaparece la evidencia de que un SMS sí
salió. Que los tests pasaran no bastaba: los tests no preguntaban por el historial, así que la
verificación (principio 12) tenía que ser mía, leyendo el diff y no solo el resultado de la suite.

### Crítica 2 · Pedí corregir el filtro repetido

**Qué vi:** en la propuesta 2, la condición `cancelada_en IS NULL` estaba copiada en cinco consultas.
Cualquier consulta nueva que la olvide mostraría citas canceladas como activas, y ninguna prueba lo
avisaría hasta que pasara.

**Decisión: corregida** (prompt 3). Es conocimiento duplicado (DRY): la regla "una cita activa es la
que no está cancelada" tiene que vivir en un solo lugar. Con la vista `citas_activas`, quien escriba
una consulta nueva ya no tiene que acordarse.

### Crítica 3 · Acepté la migración automática, con reserva

**Qué vi:** al arrancar, la app revisa si la tabla `citas` tiene la columna `cancelada_en` y, si no,
la agrega sola.

**Decisión: aceptada con reserva.** Para este proyecto es lo más simple (KISS) y la IA comprobó que
funciona con una base creada por la versión anterior. Pero en un sistema real no quiero que un
proceso cambie la estructura de la base por su cuenta al iniciar: preferiría migraciones numeradas,
revisadas en un PR y aplicadas en un paso propio del despliegue.

### Observación adicional · El contexto funcionó

La IA no tocó los tests, no agregó paquetes y siguió las convenciones del `CLAUDE.md`: nombres en
español, SQL con parámetros, invalidar la caché de `agenda` y cero advertencias. Las reglas del
repositorio y los tests escritos antes hicieron que el agente se corrigiera con nuestra propia red
de seguridad en vez de con su criterio.

## Calculadora de tokens y costo

Hecha por la IA a pedido mío (`herramientas/CalculadoraDeTokens`, con 5 pruebas). Estima los tokens
de un texto con la regla de unos 4 caracteres por token y calcula cuánto costaría enviarlo como
entrada con tres tipos de modelo: una vez, muchas veces y con caché de prompts. Una de sus pruebas
comprueba que da el mismo resultado que el medidor del curso (283 tokens con el modelo frontier
cuestan $0.004245).

Resultado con nuestro `CLAUDE.md`, que el agente recibe en cada mensaje (533 tokens, 0.267 % de una
ventana de 200,000):

| Modelo | 100,000 mensajes | Con caché |
|---|---|---|
| Frontier ($15 / 1M) | $799.50 | $79.96 |
| Medio ($3 / 1M) | $159.90 | $15.99 |
| Pequeño ($0.25 / 1M) | $13.33 | $1.33 |

Mi prompt 1 ("Implementa cancelar cita sin tocar los tests, que pasen todos") son unos 16 tokens.
