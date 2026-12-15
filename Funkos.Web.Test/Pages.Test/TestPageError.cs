using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de /Error (la página de errores de la plantilla de Razor Pages).
/// En producción, UseExceptionHandler("/Error") manda aquí cuando salta una excepción no controlada.
/// En Development no se usa (se ve la página de excepciones del desarrollador), así que la visitamos directamente.
/// </summary>
[TestFixture]
public class TestPageError : FunkosPageTest
{
    [Test]
    public async Task Error_EsPublica_SeVeSinIniciarSesion()
    {
        var respuesta = await Page.GotoAsync("/Error");

        // No pide login: la página carga sin redirigir a /LogIn
        await Expect(Page).ToHaveURLAsync(new Regex("/Error$"));
        Assert.That(respuesta, Is.Not.Null);
        Assert.That(respuesta!.Ok, Is.True, "La página de error debería responder 200");
    }

    [Test]
    public async Task Error_MuestraTituloYMensaje()
    {
        await Page.GotoAsync("/Error");

        await Expect(Page).ToHaveTitleAsync("Error - Funkos Web");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Error.", Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByText("An error occurred while processing your request.")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Error_MuestraElRequestId()
    {
        await Page.GotoAsync("/Error");

        // OnGet() rellena RequestId, así que ShowRequestId es true y se pinta dentro de un <code>
        await Expect(Page.GetByText("Request ID:")).ToBeVisibleAsync();
        await Expect(Page.Locator("code")).Not.ToBeEmptyAsync();
    }

    [Test]
    public async Task Error_MantieneElMenuDeLaWeb()
    {
        await Page.GotoAsync("/Error");

        // Usa el _Layout: desde aquí se puede volver al catálogo
        await Page.GetByRole(AriaRole.Link, new() { Name = "Catálogo" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }
}
