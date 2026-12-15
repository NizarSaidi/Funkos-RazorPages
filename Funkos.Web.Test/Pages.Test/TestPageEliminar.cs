using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de /eliminar?id=X (solo Admin).
/// Flujo: GET muestra la confirmación con los datos -> POST borra en la API -> Index.
/// Cada test crea su propio Funko: nunca se borran datos reales.
/// </summary>
[TestFixture]
public class TestPageEliminar : FunkosPageTest
{
    /// <summary>Crea un Funko de prueba y abre su confirmación desde el botón "Eliminar" de su tarjeta.</summary>
    private async Task<string> CrearYAbrirEliminacionAsync()
    {
        var nombre = NombreFunkoUnico();
        await CrearFunkoAsync(nombre);
        await BuscarEnIndexAsync(nombre);

        await TarjetaFunko(nombre).GetByRole(AriaRole.Link, new() { Name = "Eliminar" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/eliminar\\?id=\\d+", RegexOptions.IgnoreCase));
        return nombre;
    }

    [Test]
    public async Task Eliminar_SinSesion_RedirigeAlLogin()
    {
        await Page.GotoAsync("/eliminar?id=1");

        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn\\?ReturnUrl=", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Eliminar_UsuarioSinRolAdmin_RedirigeAAccesoDenegado()
    {
        await RegistrarUsuarioNuevoAsync();

        await Page.GotoAsync("/eliminar?id=1");

        await Expect(Page).ToHaveURLAsync(new Regex("/AccesoDenegado", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Eliminar_UsuarioSinRolAdmin_NoVeBotonesEliminar()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/");

        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Eliminar" })).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Eliminar_IdQueNoExiste_RedirigeAlIndex()
    {
        await IniciarSesionComoAdminAsync();

        await Page.GotoAsync("/eliminar?id=999999999");

        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }

    [Test]
    public async Task Eliminar_Admin_MuestraLaConfirmacionConLosDatos()
    {
        await IniciarSesionComoAdminAsync();

        var nombre = await CrearYAbrirEliminacionAsync();

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Confirmar eliminación" })).ToBeVisibleAsync();
        await Expect(Page.GetByText($"¿Seguro que deseas eliminar el Funko {nombre}")).ToBeVisibleAsync();
        await Expect(Page.GetByText("5 unidades")).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Sí, ELIMINAR" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task Eliminar_Cancelar_NoBorraElFunko()
    {
        await IniciarSesionComoAdminAsync();
        var nombre = await CrearYAbrirEliminacionAsync();

        await Page.GetByRole(AriaRole.Link, new() { Name = "Cancelar" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);
        await BuscarEnIndexAsync(nombre);
        await Expect(TarjetaFunko(nombre)).ToBeVisibleAsync();
        await Expect(TarjetaFunko(nombre).GetByText("Eliminado")).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Eliminar_Confirmar_BorraElFunko()
    {
        await IniciarSesionComoAdminAsync();
        var nombre = await CrearYAbrirEliminacionAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "Sí, ELIMINAR" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);

        // Según cómo borre la API, el Funko desaparece (borrado físico) o sigue en el listado
        // con la etiqueta "Eliminado" (borrado lógico, DeleteAt != null). Aceptamos los dos casos.
        await BuscarEnIndexAsync(nombre);
        var tarjeta = TarjetaFunko(nombre);
        if (await tarjeta.CountAsync() > 0)
            await Expect(tarjeta.GetByText("Eliminado")).ToBeVisibleAsync();
    }
}
