using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

[TestFixture]
public class TestPageDetalles : PageTest
{
    private const string Url = "http://localhost:5245/";

    private const string UsuarioEmail = "usuario@funkos.com";
    private const string UsuarioPassword = "User1234";

    private const string AdminEmail = "admin@funkos.com";
    private const string AdminPassword = "Admin1234";

    private async Task LoginAsync(string email, string password)
    {
        await Page.GotoAsync($"{Url}LogIn");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Page.Locator("input[name='Input.Email']").FillAsync(email);
        await Page.Locator("input[name='Input.Password']").FillAsync(password);
        await Page.Locator("form button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private async Task<long?> ObtenerPrimerFunkoIdDesdeIndexAsync()
    {
        await Page.GotoAsync(Url);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var primerEnlace = Page.Locator(".row.row-cols-1 > .col > .card a[href*='Detalles']").First;
        if (await primerEnlace.CountAsync() == 0)
        {
            return null;
        }

        var href = await primerEnlace.GetAttributeAsync("href");
        if (string.IsNullOrWhiteSpace(href))
        {
            return null;
        }

        var match = System.Text.RegularExpressions.Regex.Match(href, @"id=(\d+)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        return match.Success && long.TryParse(match.Groups[1].Value, out var id) ? id : null;
    }

    private async Task<long?> IrAPrimerDetalleAsync()
    {
        var id = await ObtenerPrimerFunkoIdDesdeIndexAsync();
        if (id is null)
        {
            return null;
        }

        await Page.GotoAsync($"{Url}Detalles?id={id.Value}");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        return id.Value;
    }

    private static int ExtraerEntero(string texto)
    {
        var digitos = new string(texto.Where(char.IsDigit).ToArray());
        return int.TryParse(digitos, out var valor) ? valor : 0;
    }

    private ILocator BadgeCarrito => Page.Locator("a[href*='Carrito'] .badge");

    [Test]
    public async Task Entrar_A_Detalles_De_Un_Funko_Muestra_Sus_Datos_Principales()
    {
        var id = await IrAPrimerDetalleAsync();
        if (id is null)
        {
            Assert.Ignore("No hay Funkos en el catálogo para comprobar Detalles.");
        }

        var titulo = Page.Locator("h1");
        await Expect(titulo).ToBeVisibleAsync();
        await Expect(titulo).Not.ToBeEmptyAsync();

        var nombreTitulo = (await titulo.TextContentAsync())?.Trim() ?? string.Empty;
        var definiciones = Page.Locator("dl.row dd");

        await Expect(definiciones.Nth(0)).ToContainTextAsync($"#{id.Value}");
        await Expect(definiciones.Nth(1)).ToHaveTextAsync(nombreTitulo);
        await Expect(definiciones.Nth(2)).Not.ToBeEmptyAsync();
        await Expect(definiciones.Nth(3)).ToContainTextAsync("unidades");
    }

    [Test]
    public async Task Entrar_A_Detalles_Con_Id_Inexistente_Redirige_Al_Index()
    {
        await Page.GotoAsync($"{Url}Detalles?id=999999999");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var uri = new Uri(Page.Url);
        Assert.That(uri.AbsolutePath.TrimEnd('/'), Is.EqualTo(string.Empty).Or.EqualTo("/Index"));
        await Expect(Page.Locator("#titulo")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Imagen_En_Detalles_Tiene_Atributo_Alt_Con_Nombre_Del_Funko_Y_Src_Valido()
    {
        var id = await IrAPrimerDetalleAsync();
        if (id is null)
        {
            Assert.Ignore("No hay Funkos en el catálogo para comprobar la imagen en Detalles.");
        }

        var nombre = (await Page.Locator("h1").TextContentAsync())?.Trim() ?? string.Empty;
        var imagen = Page.Locator(".card img.img-fluid").First;

        await Expect(imagen).ToBeVisibleAsync();
        await Expect(imagen).ToHaveAttributeAsync("alt", nombre);

        var src = await imagen.GetAttributeAsync("src");
        Assert.That(string.IsNullOrWhiteSpace(src), Is.False);
    }

    [Test]
    public async Task Sin_Iniciar_Sesion_Muestra_Enlace_A_Login_Con_ReturnUrl_A_Detalles()
    {
        var id = await IrAPrimerDetalleAsync();
        if (id is null)
        {
            Assert.Ignore("No hay Funkos en el catálogo.");
        }

        await Expect(Page.Locator("form[method='post'] input[name='cantidad']")).ToHaveCountAsync(0);

        var enlaceLogin = Page.Locator("a[href*='LogIn'][href*='returnUrl=']").First;
        await Expect(enlaceLogin).ToBeVisibleAsync();

        var href = await enlaceLogin.GetAttributeAsync("href") ?? string.Empty;
        var hrefDecodificado = Uri.UnescapeDataString(href);

        Assert.That(href, Does.Contain("returnUrl=").IgnoreCase);
        Assert.That(hrefDecodificado, Does.Contain("/Detalles").IgnoreCase);
        Assert.That(hrefDecodificado, Does.Contain($"id={id.Value}"));
    }

    [Test]
    public async Task Usuario_Normal_No_Ve_El_Campo_Proveedor_En_Detalles()
    {
        var id = await ObtenerPrimerFunkoIdDesdeIndexAsync();
        if (id is null)
        {
            Assert.Ignore("No hay Funkos en el catálogo.");
        }

        await LoginAsync(UsuarioEmail, UsuarioPassword);
        await Page.GotoAsync($"{Url}Detalles?id={id.Value}");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var terminos = await Page.Locator("dl.row dt").AllTextContentsAsync();
        // 6 campos: Id, Nombre, Precio, Stock, Categoría y Visitas (contador de la cookie). Sin Proveedor.
        Assert.That(terminos.Count, Is.EqualTo(6),
            $"Sin rol Admin, el <dl> en Detalles debe tener exactamente 6 campos (Id, Nombre, Precio, Stock, Categoría, Visitas), pero se encontraron {terminos.Count}: [{string.Join(", ", terminos)}]");
    }

    [Test]
    public async Task Administrador_Ve_El_Campo_Proveedor_En_Detalles()
    {
        var id = await ObtenerPrimerFunkoIdDesdeIndexAsync();
        if (id is null)
        {
            Assert.Ignore("No hay Funkos en el catálogo.");
        }

        await LoginAsync(AdminEmail, AdminPassword);
        Assert.That(Page.Url, Does.Not.Contain("LogIn").IgnoreCase, "El login de admin no redirigió correctamente.");

        await Page.GotoAsync($"{Url}Detalles?id={id.Value}");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var terminos = await Page.Locator("div.card dl.row dt").AllTextContentsAsync();
        // 7 campos: los 6 de cualquier usuario (incluido Visitas) + Proveedor, que solo ve el Admin
        Assert.That(terminos.Count, Is.EqualTo(7),
            $"Se esperaban 7 campos (<dt>) con rol Admin, pero se encontraron {terminos.Count}: [{string.Join(", ", terminos)}]");
    }

    [Test]
    public async Task Mensaje_Exito_En_Detalles_Desaparece_Al_Recargar_La_Pagina()
    {
        var id = await ObtenerPrimerFunkoIdDesdeIndexAsync();
        if (id is null)
        {
            Assert.Ignore("No hay Funkos en el catálogo.");
        }

        await LoginAsync(UsuarioEmail, UsuarioPassword);
        await Page.GotoAsync($"{Url}Detalles?id={id.Value}");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var formulario = Page.Locator("form[method='post']:has(input[name='cantidad'])").First;
        if (await formulario.CountAsync() == 0)
        {
            Assert.Fail($"No se renderizó el formulario de añadir al carrito en {Page.Url}. Revisa sesión o stock.");
        }

        var botonSubmit = formulario.Locator("button[type='submit']").First;
        if (await botonSubmit.IsDisabledAsync())
        {
            Assert.Ignore("El Funko seleccionado no tiene stock disponible.");
        }

        await botonSubmit.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var mensajeExito = Page.GetByTestId("mensaje-exito");
        await Expect(mensajeExito).ToBeVisibleAsync();

        await Page.ReloadAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(mensajeExito).ToHaveCountAsync(0);
    }
    [Test]
    public async Task Boton_Volver_En_Detalles_Regresa_Al_Index()
    {
        var id = await IrAPrimerDetalleAsync();
        if (id is null)
        {
            Assert.Ignore("No hay Funkos en el catálogo.");
        }

        var enlaceVolver = Page.Locator("div.d-flex.gap-2 a.btn-outline-secondary").First;
        await Expect(enlaceVolver).ToBeVisibleAsync();
        await enlaceVolver.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var uri = new Uri(Page.Url);
        Assert.That(uri.AbsolutePath.TrimEnd('/'), Is.EqualTo(string.Empty).Or.EqualTo("/Index"));
        await Expect(Page.Locator("#titulo")).ToBeVisibleAsync();
    }
}