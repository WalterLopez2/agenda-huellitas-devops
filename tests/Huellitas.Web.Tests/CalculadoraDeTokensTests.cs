using CalculadoraDeTokens;

namespace Huellitas.Web.Tests;

public class CalculadoraDeTokensTests
{
    private static Modelo ModeloLlamado(string inicio) => Estimador.Modelos.Single(m => m.Nombre.StartsWith(inicio));

    [Fact]
    public void Estimar_TextoCorto_CuentaCaracteresPalabrasYTokens()
    {
        var estimacion = Estimador.Estimar("hola mundo");

        Assert.Equal(10, estimacion.Caracteres);
        Assert.Equal(2, estimacion.Palabras);
        Assert.Equal(3, estimacion.Tokens);
    }

    [Fact]
    public void Costo_283TokensConElModeloFrontier_CoincideConElMedidorDelCurso()
    {
        var unaVez = Estimador.Costo(283, ModeloLlamado("Frontier"), veces: 1);
        var milVeces = Estimador.Costo(283, ModeloLlamado("Frontier"), veces: 1_000);

        Assert.Equal(0.004245m, unaVez);
        Assert.Equal(4.245m, milVeces);
    }

    [Fact]
    public void Costo_MismoTexto_ElFrontierCuesta60VecesMasQueElPequeno()
    {
        var frontier = Estimador.Costo(1_000, ModeloLlamado("Frontier"), veces: 1);
        var pequeno = Estimador.Costo(1_000, ModeloLlamado("Pequeño"), veces: 1);

        Assert.Equal(60m, frontier / pequeno);
    }

    [Fact]
    public void CostoConCache_TextoRepetidoMilVeces_SoloLaPrimeraVezSeCobraCompleta()
    {
        var conCache = Estimador.CostoConCache(100, ModeloLlamado("Medio"), veces: 1_000);

        Assert.Equal(0.0003m + 999 * 0.00003m, conCache);
    }

    [Fact]
    public void PorcentajeDeLaVentana_DiezMilTokens_EsEl5PorCiento()
    {
        var estimacion = new Estimacion(Caracteres: 40_000, Palabras: 0, Tokens: 10_000);

        Assert.Equal(5.0, estimacion.PorcentajeDeLaVentana);
    }
}
