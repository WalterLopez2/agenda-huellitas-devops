# ADR 0002: Qué palancas de escalabilidad usar ahora y cuáles dejar para después

- **Estado:** Aceptada
- **Fecha:** 2026-11-30

## Contexto

Con la cola y el worker del ADR 0001, agendar ya no espera a TelcoNet. Volví a medir con
`herramientas/PruebaDeCarga` (20 citas a la vez, cinco corridas):

| | API anterior | API con cola |
|---|---|---|
| Respuesta promedio | 2,119 ms | entre 126 y 334 ms |
| Respuesta más lenta | 2,144 ms | entre 215 y 1,031 ms |

La mejora es de unas 8 veces, pero las corridas varían bastante. La causa es que **SQLite permite
un solo escritor a la vez**: las 20 transacciones que agendan se forman en fila. El cuello de
botella se movió de TelcoNet a la base de datos.

Además, la agenda tiene un patrón claro: se consulta la disponibilidad muchas más veces de las que
se agenda, y la lista de citas crece todos los días.

## Decisión

Aplicamos ahora las palancas baratas y que atacan problemas medidos o seguros:

| Palanca | Qué hicimos | Por qué ahora |
|---|---|---|
| **Trabajo asíncrono** | Cola persistente y worker (ADR 0001) | Era el problema más grande: 2 s por petición |
| **Estado fuera del proceso** | Citas y mensajes en la base de datos, nada en memoria | Sin esto no se puede tener más de una instancia del API |
| **Escalar horizontalmente los workers** | Varios workers toman mensajes con un `UPDATE` atómico | Vaciar la cola más rápido es tan simple como abrir otro worker |
| **Caché** | `/disponibilidad` se guarda 5 min por fecha y se invalida al agendar | Es la consulta más frecuente y cambia poco |
| **Paginación** | `GET /citas` pide fecha y devuelve máximo 100 | La tabla solo crece; devolverla completa empeora cada día |
| **Índices** | Por fecha de la cita y por estado de la cola | Las dos consultas más frecuentes dejan de recorrer la tabla |

Y dejamos para después, con la señal que nos diría que llegó el momento:

| Palanca | Señal para aplicarla |
|---|---|
| **Pasar de SQLite a PostgreSQL** | Necesitar más de un servidor, o que la respuesta al agendar pase de 1 s con la carga real |
| **Varias instancias del API detrás de un balanceador** | Que un solo proceso no alcance; el API ya no guarda estado, así que está listo |
| **Caché distribuida (Redis)** | Tener varias instancias del API: hoy la caché vive en memoria y cada instancia invalidaría solo la suya |
| **Microservicios** | Que distintos equipos necesiten desplegar partes por separado. Hoy no existe ese equipo |
| **CDN para la página web** | Tráfico desde muchos lugares; hoy la usa una recepcionista |

## Consecuencias

**Positivas**
- Cada palanca aplicada está respaldada por una medición o por una prueba automática
  (`EscalabilidadTests`, `ApiCitasTests`, `ColaDeMensajesTests`).
- Las palancas que dejamos para después están anotadas con su condición, no olvidadas.

**Negativas y riesgos aceptados**
- La caché puede mostrar hasta 5 minutos de datos viejos si alguien escribe en la base sin pasar
  por el API. Hoy no existe ese camino.
- El límite real del sistema es un escritor a la vez en SQLite. Lo aceptamos porque las citas de una
  tienda se agendan de una en una, no de 20 en 20.
