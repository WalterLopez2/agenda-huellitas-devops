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

Me quedé con la **propuesta 2**.

## Mis críticas al diff

<!-- Mínimo tres. Para cada una: qué viste en el código, si lo aceptas, lo corriges o lo rechazas,
     y con qué principio del curso lo justificas (por número). -->

### Crítica 1

### Crítica 2

### Crítica 3

## Qué aprendí de dirigir a la IA
