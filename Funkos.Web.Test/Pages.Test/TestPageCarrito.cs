using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de /carrito. El carrito se guarda en la SESIÓN del servidor, y cada test
/// empieza con un navegador nuevo, así que cada test empieza con el carrito vacío.
/// Para añadir: Index -> "Añadir al carrito" (enlace a Detalles) -> botón "Añadir al carrito" (POST).
/// Los data-testid de Carrito.cshtml nos dan localizadores estables.
/// </summary>
[TestFixture]
public class TestPageCarrito : FunkosPageTest
{
    private ILocator CarritoVacio => Page.GetByTestId("carrito-vacio");
    private ILocator LineasCarrito => Page.GetByTestId("linea-carrito");
    private ILocator MensajeExito => Page.GetByTestId("mensaje-exito");

    /// <summary>
    /// Añade al carrito el primer Funko con stock del catálogo.
    /// Si el catálogo no tiene ninguno, el test se ignora (no podemos probar nada).
    /// </summary>
    private async Task AnadirPrimerFunkoConStockAsync(int stockMinimo = 1)
    {
        // StockMin: filtro del Index, así el botón de Detalles no estará deshabilitado
        await Page.GotoAsync($"/?StockMin={stockMinimo}");

        var enlacesAnadir = Page.GetByRole(AriaRole.Link, new() { Name = "Añadir al carrito" });
        if (await enlacesAnadir.CountAsync() == 0)
            Assert.Ignore("No hay Funkos con stock en el catálogo para probar el carrito");

        await enlacesAnadir.First.ClickAsync();

        // En Detalles, con sesión iniciada, "Añadir al carrito" es un botón de un formulario POST
        await Page.GetByRole(AriaRole.Button, new() { Name = "Añadir al carrito" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/carrito$", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Carrito_SinSesion_RedirigeAlLogin()
    {
        await Page.GotoAsync("/carrito");

        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn\\?ReturnUrl=", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Carrito_UsuarioNuevo_EstaVacio()
    {
        await RegistrarUsuarioNuevoAsync();

        await Page.GotoAsync("/carrito");

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Tu carrito" })).ToBeVisibleAsync();
        await Expect(CarritoVacio).ToHaveTextAsync("Tu carrito está vacío.");
        await Expect(Page.GetByTestId("tabla-carrito")).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Carrito_AnadirFunko_ApareceEnElCarrito()
    {
        await RegistrarUsuarioNuevoAsync();

        await AnadirPrimerFunkoConStockAsync();

        await Expect(MensajeExito).ToContainTextAsync("se ha añadido al carrito");
        await Expect(LineasCarrito).ToHaveCountAsync(1);
        await Expect(Page.GetByTestId("total-carrito")).ToContainTextAsync("1 unidad");
    }

    [Test]
    public async Task Carrito_AnadirDosVecesElMismo_SumaUnidades()
    {
        await RegistrarUsuarioNuevoAsync();

        // Stock mínimo 2: CarritoService no deja pasar del stock disponible (Math.Min)
        await AnadirPrimerFunkoConStockAsync(stockMinimo: 2);
        // Volvemos atrás (carrito -> detalles) y lo añadimos otra vez
        await Page.GoBackAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Añadir al carrito" }).ClickAsync();

        // Mismo Funko: sigue habiendo UNA línea, pero con 2 unidades
        await Expect(LineasCarrito).ToHaveCountAsync(1);
        await Expect(Page.GetByTestId("total-carrito")).ToContainTextAsync("2 unidades");
    }

    [Test]
    public async Task Carrito_QuitarFunko_DejaElCarritoVacio()
    {
        await RegistrarUsuarioNuevoAsync();
        await AnadirPrimerFunkoConStockAsync();

        await LineasCarrito.First.GetByRole(AriaRole.Button, new() { Name = "Quitar" }).ClickAsync();

        await Expect(MensajeExito).ToHaveTextAsync("Funko retirado del carrito.");
        await Expect(CarritoVacio).ToBeVisibleAsync();
    }

    [Test]
    public async Task Carrito_Vaciar_DejaElCarritoVacio()
    {
        await RegistrarUsuarioNuevoAsync();
        await AnadirPrimerFunkoConStockAsync();

        await Page.GetByTestId("boton-vaciar").ClickAsync();

        await Expect(MensajeExito).ToHaveTextAsync("Carrito vaciado.");
        await Expect(CarritoVacio).ToBeVisibleAsync();
    }

    /*([Test]
    public async Task Carrito_CerrarSesion_NoMantieneElCarritoEnOtroUsuario()
    {
        await RegistrarUsuarioNuevoAsync();
        await AnadirPrimerFunkoConStockAsync();

        // Otro usuario en el MISMO navegador
        await BotonLogOut.ClickAsync();
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/carrito");

        // OJO: si este test falla, el carrito (guardado en sesión con una clave fija, "Funkos.Carrito")
        // no se borra al cerrar sesión: LogOut solo hace SignOutAsync, no limpia la sesión.
        await Expect(CarritoVacio).ToBeVisibleAsync();
    })*/
}
