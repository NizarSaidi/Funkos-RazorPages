using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de /nuevo (solo Admin).
/// Autorización: sin sesión -> /LogIn; con sesión pero sin rol Admin -> /AccesoDenegado.
/// Los tests de Admin necesitan FUNKOS_ADMIN_EMAIL y FUNKOS_ADMIN_PASSWORD (si no, se ignoran).
/// </summary>
[TestFixture]
public class TestPageNuevo : FunkosPageTest
{
    private ILocator BotonCrear => Page.GetByRole(AriaRole.Button, new() { Name = "Crear Funko" });

    [Test]
    public async Task Nuevo_SinSesion_RedirigeAlLogin()
    {
        await Page.GotoAsync("/nuevo");

        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn\\?ReturnUrl=%2Fnuevo", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Nuevo_UsuarioSinRolAdmin_RedirigeAAccesoDenegado()
    {
        await RegistrarUsuarioNuevoAsync();

        await Page.GotoAsync("/nuevo");

        // Autenticado pero sin permiso -> AccessDeniedPath de la cookie
        await Expect(Page).ToHaveURLAsync(new Regex("/AccesoDenegado", RegexOptions.IgnoreCase));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Acceso denegado" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task Nuevo_UsuarioSinRolAdmin_NoVeElEnlaceEnElMenu()
    {
        await RegistrarUsuarioNuevoAsync();

        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Nuevo Funko" })).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Nuevo_Admin_VeElEnlaceYElFormulario()
    {
        await IniciarSesionComoAdminAsync();

        // Exact = true: en el Index también está el botón "+ Nuevo Funko"
        await Page.GetByRole(AriaRole.Link, new() { Name = "Nuevo Funko", Exact = true }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/nuevo$", RegexOptions.IgnoreCase));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Nuevo Funko" })).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Nombre")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Precio")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Stock")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Categoría")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Proveedor")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Imagen")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Nuevo_FormularioVacio_MuestraErroresDeValidacion()
    {
        await IniciarSesionComoAdminAsync();
        await Page.GotoAsync("/nuevo");

        await BotonCrear.ClickAsync();

        await Expect(Page.GetByText("El nombre es obligatorio")).ToBeVisibleAsync();
        // El precio empieza en 0, que está fuera del [Range(1, 10000)]
        await Expect(Page.GetByText("El precio debe estar entre 1 y 10000 €")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Selecciona una categoría")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Selecciona un proveedor")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/nuevo$", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Nuevo_PrecioFueraDeRango_MuestraError()
    {
        await IniciarSesionComoAdminAsync();
        await Page.GotoAsync("/nuevo");

        await RellenarFormularioFunkoAsync(NombreFunkoUnico(), "20000", "5");
        await BotonCrear.ClickAsync();

        await Expect(Page.GetByText("El precio debe estar entre 1 y 10000 €")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Nuevo_DatosCorrectos_CreaElFunkoYApareceEnElCatalogo()
    {
        await IniciarSesionComoAdminAsync();
        var nombre = NombreFunkoUnico();

        await CrearFunkoAsync(nombre);

        // Lo buscamos en el Index para confirmar que se ha guardado
        await BuscarEnIndexAsync(nombre);
        await Expect(TarjetaFunko(nombre)).ToBeVisibleAsync();
        await Expect(TarjetaFunko(nombre)).ToContainTextAsync("Stock: 5");
    }

    [Test]
    public async Task Nuevo_Cancelar_VuelveAlIndex()
    {
        await IniciarSesionComoAdminAsync();
        await Page.GotoAsync("/nuevo");

        await Page.GetByRole(AriaRole.Link, new() { Name = "Cancelar" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }
}
