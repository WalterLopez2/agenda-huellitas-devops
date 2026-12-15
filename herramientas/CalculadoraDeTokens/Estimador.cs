namespace CalculadoraDeTokens;

public sealed record Modelo(string Nombre, decimal DolaresPorMillonDeTokens);

public sealed record Estimacion(int Caracteres, int Palabras, int Tokens)
{
    public double PorcentajeDeLaVentana => Tokens * 100.0 / Estimador.VentanaDeContexto;
}

public static class Estimador
{
    public const int CaracteresPorToken = 4;
    public const int VentanaDeContexto = 200_000;

    // Los proveedores cobran alrededor de una décima parte por los tokens que se repiten entre llamadas (caché de prompts).
    public const decimal FraccionQueSeCobraConCache = 0.10m;

    public static readonly IReadOnlyList<Modelo> Modelos =
    [
        new("Frontier (el más capaz)", 15m),
        new("Medio (el caballo de batalla)", 3m),
        new("Pequeño (rápido y barato)", 0.25m)
    ];

    public static Estimacion Estimar(string texto) => new(
        texto.Length,
        texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length,
        (int)Math.Ceiling(texto.Length / (double)CaracteresPorToken));

    public static decimal Costo(int tokens, Modelo modelo, int veces) =>
        tokens * modelo.DolaresPorMillonDeTokens / 1_000_000m * veces;

    public static decimal CostoConCache(int tokens, Modelo modelo, int veces) =>
        veces <= 0 ? 0m : Costo(tokens, modelo, 1) + Costo(tokens, modelo, veces - 1) * FraccionQueSeCobraConCache;
}
