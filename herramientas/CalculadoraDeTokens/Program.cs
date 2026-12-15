using System.Globalization;
using CalculadoraDeTokens;

const int VecesPorDefecto = 100_000;

if (args.Length == 0 && !Console.IsInputRedirected)
{
    Console.WriteLine("Uso: dotnet run --project herramientas/CalculadoraDeTokens -- <archivo> [veces]");
    Console.WriteLine("  o: Get-Content prompt.txt | dotnet run --project herramientas/CalculadoraDeTokens");
    return 1;
}

var origen = args.Length > 0 ? args[0] : "entrada estándar";
var texto = args.Length > 0 ? File.ReadAllText(args[0]) : Console.In.ReadToEnd();
var veces = args.Length > 1 ? int.Parse(args[1]) : VecesPorDefecto;

var estimacion = Estimador.Estimar(texto);
var dinero = CultureInfo.InvariantCulture;

Console.WriteLine($"Texto:       {origen}");
Console.WriteLine($"Caracteres:  {estimacion.Caracteres:N0}");
Console.WriteLine($"Palabras:    {estimacion.Palabras:N0}");
Console.WriteLine($"Tokens:      {estimacion.Tokens:N0} (aprox., {Estimador.CaracteresPorToken} caracteres por token)");
Console.WriteLine($"Contexto:    {estimacion.PorcentajeDeLaVentana:0.000} % de una ventana de {Estimador.VentanaDeContexto:N0} tokens");
Console.WriteLine();
Console.WriteLine($"{"Modelo",-32}{"$ / 1M",9}{"1 vez",13}{$"{veces:N0} veces",18}{"con caché",14}");

foreach (var modelo in Estimador.Modelos)
{
    Console.WriteLine(
        $"{modelo.Nombre,-32}" +
        $"{modelo.DolaresPorMillonDeTokens.ToString("0.00", dinero),9}" +
        $"{Estimador.Costo(estimacion.Tokens, modelo, 1).ToString("0.000000", dinero),13}" +
        $"{Estimador.Costo(estimacion.Tokens, modelo, veces).ToString("N2", dinero),18}" +
        $"{Estimador.CostoConCache(estimacion.Tokens, modelo, veces).ToString("N2", dinero),14}");
}

Console.WriteLine();
Console.WriteLine("Solo tokens de entrada. La tokenización real depende de cada modelo: importa el orden de magnitud.");
return 0;
