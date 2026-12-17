using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de /LogOut.
/// GET muestra una confirmación (o redirige al Index si no hay sesión); POST borra la cookie.
/// El botón "Cerrar sesión" del menú hace el POST directamente.
/// </summary>
[TestFixture]
public class TestPageLogOut : FunkosPageTest
{
    [Test]
    public async Task LogOut_SinSesion_RedirigeAlIndex()
    {
        await Page.GotoAsync("/LogOut");

        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }

    [Test]
    public async Task LogOut_ConSesion_MuestraConfirmacion()
    {
        await RegistrarUsuarioNuevoAsync();

        await Page.GotoAsync("/LogOut");

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Cerrar sesión" })).ToBeVisibleAsync();
        await Expect(Page.GetByText("¿Seguro que quieres cerrar la sesión")).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogOut_ConfirmarEnLaPagina_CierraSesion()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/LogOut");

        // Botón de la página (dentro de <main>), no el del menú, que se llama igual
        await Page.Locator("main").GetByRole(AriaRole.Button, new() { Name = "Cerrar sesión" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);
        await Expect(Page.GetByText("Has cerrado sesión correctamente")).ToBeVisibleAsync();
        await Expect(EnlaceLogIn).ToBeVisibleAsync();
        await Expect(BotonLogOut).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task LogOut_Cancelar_MantieneLaSesion()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/LogOut");

        await Page.GetByRole(AriaRole.Link, new() { Name = "Cancelar" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);
        await Expect(BotonLogOut).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogOut_BotonDelMenu_CierraSesion()
    {
        await RegistrarUsuarioNuevoAsync();

        // El formulario del layout hace POST /LogOut sin pasar por la confirmación
        await BotonLogOut.ClickAsync();

        await Expect(Page.GetByText("Has cerrado sesión correctamente")).ToBeVisibleAsync();
        await Expect(EnlaceLogIn).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogOut_DespuesDeCerrar_NoSePuedeEntrarEnMiZona()
    {
        await RegistrarUsuarioNuevoAsync();
        await BotonLogOut.ClickAsync();
        await Expect(EnlaceLogIn).ToBeVisibleAsync();

        // La cookie ya no existe: la página protegida nos manda al login
        await Page.GotoAsync("/MiZona");

        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn\\?ReturnUrl="));
    }
}
