using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de /editar?id=X (solo Admin).
/// Flujo: GET carga el Funko de la API y rellena el formulario -> POST hace PUT en la API -> Index.
/// Cada test crea su propio Funko para no modificar datos reales.
/// </summary>
[TestFixture]
public class TestPageEditar : FunkosPageTest
{
    private ILocator BotonGuardar => Page.GetByRole(AriaRole.Button, new() { Name = "Guardar cambios" });

    /// <summary>Crea un Funko de prueba y abre su página de edición desde el botón "Editar" de su tarjeta.</summary>
    private async Task<string> CrearYAbrirEdicionAsync()
    {
        var nombre = NombreFunkoUnico();
        await CrearFunkoAsync(nombre);
        await BuscarEnIndexAsync(nombre);

        await TarjetaFunko(nombre).GetByRole(AriaRole.Link, new() { Name = "Editar" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/editar\\?id=\\d+", RegexOptions.IgnoreCase));
        return nombre;
    }

    [Test]
    public async Task Editar_SinSesion_RedirigeAlLogin()
    {
        await Page.GotoAsync("/editar?id=1");

        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn\\?ReturnUrl=", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Editar_UsuarioSinRolAdmin_RedirigeAAccesoDenegado()
    {
        await RegistrarUsuarioNuevoAsync();

        await Page.GotoAsync("/editar?id=1");

        await Expect(Page).ToHaveURLAsync(new Regex("/AccesoDenegado", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Editar_UsuarioSinRolAdmin_NoVeBotonesEditar()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/");

        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Editar" })).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Editar_IdQueNoExiste_RedirigeAlIndex()
    {
        await IniciarSesionComoAdminAsync();

        await Page.GotoAsync("/editar?id=999999999");

        // OnGetAsync: si la API no lo encuentra, vuelve al listado
        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }

    [Test]
    public async Task Editar_Admin_FormularioVieneRellenoConLosDatosActuales()
    {
        await IniciarSesionComoAdminAsync();

        var nombre = await CrearYAbrirEdicionAsync();

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Editar Funko" })).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Nombre")).ToHaveValueAsync(nombre);
        await Expect(Page.GetByLabel("Precio")).ToHaveValueAsync(new Regex("^19[.,]99"));
        await Expect(Page.GetByLabel("Stock")).ToHaveValueAsync("5");
    }

    [Test]
    public async Task Editar_CambiarDatos_GuardaYSeVenEnElCatalogo()
    {
        await IniciarSesionComoAdminAsync();
        await CrearYAbrirEdicionAsync();
        var nombreNuevo = NombreFunkoUnico();

        await Page.GetByLabel("Nombre").FillAsync(nombreNuevo);
        await Page.GetByLabel("Stock").FillAsync("8");
        await BotonGuardar.ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);
        await BuscarEnIndexAsync(nombreNuevo);
        await Expect(TarjetaFunko(nombreNuevo)).ToBeVisibleAsync();
        await Expect(TarjetaFunko(nombreNuevo)).ToContainTextAsync("Stock: 8");
    }

    [Test]
    public async Task Editar_NombreVacio_MuestraError()
    {
        await IniciarSesionComoAdminAsync();
        await CrearYAbrirEdicionAsync();

        await Page.GetByLabel("Nombre").FillAsync("");
        await BotonGuardar.ClickAsync();

        await Expect(Page.GetByText("El nombre es obligatorio")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/editar", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Editar_StockCero_MuestraError()
    {
        await IniciarSesionComoAdminAsync();
        await CrearYAbrirEdicionAsync();

        // En Editar el stock debe ser >= 1 ([Range(1, int.MaxValue)]), a diferencia de Nuevo
        await Page.GetByLabel("Stock").FillAsync("0");
        await BotonGuardar.ClickAsync();

        await Expect(Page.GetByText("El stock debe ser mayor que 0")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Editar_Cancelar_NoGuardaLosCambios()
    {
        await IniciarSesionComoAdminAsync();
        var nombre = await CrearYAbrirEdicionAsync();

        await Page.GetByLabel("Nombre").FillAsync("Esto no se debe guardar");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Cancelar" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(UrlIndex);
        await BuscarEnIndexAsync(nombre);
        await Expect(TarjetaFunko(nombre)).ToBeVisibleAsync();
    }
}
