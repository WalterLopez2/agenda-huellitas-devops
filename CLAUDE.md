# Reglas del repositorio para asistentes de IA

Agenda web de citas de baño y peluquería de la tienda Huellitas: API ASP.NET Core (.NET 10),
worker de avisos, SQLite y una página estática en `src/Huellitas.Web.Api/wwwroot`.

## Comandos

- Compilar: `dotnet build -c Release -warnaserror` (cero advertencias).
- Pruebas: `dotnet test`. Tienen que pasar todas antes de dar una tarea por terminada.
- Pruebas E2E: `cd e2e && npx playwright test`.

## Dónde va cada cosa

- Reglas del negocio (horario, precios, validaciones): `src/Huellitas.Web.Nucleo/Agenda.cs`.
- Acceso a datos: `RepositorioCitas` y `ColaDeMensajes`. Las tablas nuevas se agregan al esquema
  de `BaseDeDatos` con `CREATE ... IF NOT EXISTS`.
- Endpoints: `src/Huellitas.Web.Api/Program.cs`.
- Si un cambio modifica lo que devuelve `/disponibilidad`, hay que invalidar la caché con la etiqueta `agenda`.

## Convenciones de código

- Nombres de clases, métodos y variables en español, que digan qué hacen.
- Sin números mágicos: constantes con nombre.
- Dinero con `decimal`; en la base de datos, en centavos (`INTEGER`).
- SQL siempre con parámetros (`$nombre`), nunca concatenando texto.
- Comentarios solo para explicar una regla del negocio, nunca para narrar el código.

## Pruebas

- xUnit con el patrón Arrange / Act / Assert y nombres `Metodo_Escenario_ResultadoEsperado`.
- Cada prueba usa su propia base temporal (`BaseDeDatosTemporal`); las de API usan `WebApplicationFactory<Program>`.
- **Las pruebas son el contrato.** Nunca borres, comentes, saltes (`Skip`) ni cambies lo que espera una
  prueba para hacerla pasar. Si una prueba parece incorrecta, detente y explica por qué.

## Límites

- No agregues paquetes NuGet ni npm sin que se pidan explícitamente.
- No modifiques los ADR existentes en `adr/`, el pipeline en `.github/workflows/` ni el `Dockerfile`
  si la tarea no lo pide.
- No bajes la exigencia del compilador (`-warnaserror`) ni de las pruebas.

## Commits

- Conventional Commits en español: `feat(...)`, `fix(...)`, `test(...)`, `refactor(...)`, `docs(...)`.
- Un commit por cambio lógico. El cuerpo explica el porqué, no el qué.
