using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E del contador de visitas de /Detalles.
/// El contador se guarda en una cookie por Funko ("Funkos.Visitas.{id}") en el NAVEGADOR.
/// Como cada test empieza con un contexto nuevo (sin cookies), cada test empieza con el contador a 0.
/// </summary>
[TestFixture]
public class TestPageDetalles : FunkosPageTest
{
    /// <summary>Número de visitas que muestra la ficha del Funko.</summary>
    private ILocator ContadorVisitas => Page.GetByTestId("contador-visitas");

    /// <summary>
    /// Busca en el Index el enlace a los detalles del primer Funko y devuelve su URL (ej.: "/Detalles?id=1").
    /// Si el catálogo está vacío, el test se ignora.
    /// </summary>
    private async Task<string> UrlDetallesPrimerFunkoAsync()
    {
        await Page.GotoAsync("/");

        // Cualquier enlace cuyo href lleve a Detalles con un id
        var enlaces = Page.Locator("a[href*='/Detalles?id=' i]");
        if (await enlaces.CountAsync() == 0)
            Assert.Ignore("No hay Funkos en el catálogo para probar los detalles");

        return (await enlaces.First.GetAttributeAsync("href"))!;
    }

    [Test]
    public async Task Detalles_PrimeraVisita_ContadorEnUno()
    {
        var url = await UrlDetallesPrimerFunkoAsync();

        await Page.GotoAsync(url);

        await Expect(Page.GetByText("Visitas", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(ContadorVisitas).ToHaveTextAsync("1");
    }

    [Test]
    public async Task Detalles_SegundaVisita_ContadorPasaDeUnoADos()
    {
        var url = await UrlDetallesPrimerFunkoAsync();

        // 1ª visita: el navegador no lleva cookie -> el servidor responde con Set-Cookie = 1
        await Page.GotoAsync(url);
        await Expect(ContadorVisitas).ToHaveTextAsync("1");

        // 2ª visita: el navegador ENVÍA la cookie (=1) -> el servidor suma 1 y responde con 2
        await Page.GotoAsync(url);
        await Expect(ContadorVisitas).ToHaveTextAsync("2");
    }

    [Test]
    public async Task Detalles_Visita_GuardaElContadorEnUnaCookieHttpOnly()
    {
        var url = await UrlDetallesPrimerFunkoAsync();

        await Page.GotoAsync(url);
        await Expect(ContadorVisitas).ToHaveTextAsync("1");

        // Context.CookiesAsync(): las cookies que tiene guardadas el navegador de este test
        var cookies = await Context.CookiesAsync();
        var cookieVisitas = cookies.SingleOrDefault(c => c.Name.StartsWith("Funkos.Visitas."));

        Assert.That(cookieVisitas, Is.Not.Null, "Debe existir la cookie Funkos.Visitas.{id}");
        Assert.That(cookieVisitas!.Value, Is.EqualTo("1"));
        Assert.That(cookieVisitas.HttpOnly, Is.True, "JavaScript no debe poder leerla");
    }
}
