using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de la página /Registrarse.
/// Flujo: GET muestra el formulario -> POST crea el usuario (rol User) -> inicia sesión y redirige al Index.
/// </summary>
[TestFixture]
public class TestPageResigstrarse : FunkosPageTest
{
    /// <summary>Botón de envío del formulario (también hay un título "Crear cuenta", por eso buscamos el botón).</summary>
    private ILocator BotonCrearCuenta => Page.GetByRole(AriaRole.Button, new() { Name = "Crear cuenta" });

    /// <summary>Rellena el formulario de registro con los datos indicados.</summary>
    private async Task RellenarFormularioAsync(string email, string password, string confirmar)
    {
        await Page.GetByLabel("Nombre").FillAsync("Ana");
        await Page.GetByLabel("Apellido").FillAsync("Prueba");
        await Page.GetByLabel("Email").FillAsync(email);
        // Exact = true: "Contraseña" no debe coincidir también con "Repite la contraseña"
        await Page.GetByLabel("Contraseña", new() { Exact = true }).FillAsync(password);
        await Page.GetByLabel("Repite la contraseña").FillAsync(confirmar);
    }

    [Test]
    public async Task Registrarse_MuestraElFormulario()
    {
        await Page.GotoAsync("/Registrarse");

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Crear cuenta" })).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Nombre")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Apellido")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Email")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Contraseña", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Repite la contraseña")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Registrarse_CamposVacios_MuestraErroresDeValidacion()
    {
        await Page.GotoAsync("/Registrarse");

        await BotonCrearCuenta.ClickAsync();

        // Un mensaje por cada [Required] de RegistroInput
        await Expect(Page.GetByText("El nombre es obligatorio")).ToBeVisibleAsync();
        await Expect(Page.GetByText("El apellido es obligatorio")).ToBeVisibleAsync();
        await Expect(Page.GetByText("El email es obligatorio")).ToBeVisibleAsync();
        await Expect(Page.GetByText("La contraseña es obligatoria")).ToBeVisibleAsync();
        // El texto del error es igual que la etiqueta del campo: buscamos solo en el <span> del error
        await Expect(Page.Locator("#Input_ConfirmarPassword-error")).ToHaveTextAsync("Repite la contraseña");
    }

    [Test]
    public async Task Registrarse_PasswordDebil_MuestraError()
    {
        await Page.GotoAsync("/Registrarse");

        // Solo letras: no cumple la regex (mínimo 8 caracteres, una letra y un número)
        await RellenarFormularioAsync(EmailUnico(), "soloLetras", "soloLetras");
        await BotonCrearCuenta.ClickAsync();

        await Expect(Page.GetByText("La contraseña debe tener entre 8 y 100 caracteres e incluir al menos una letra y un número"))
            .ToBeVisibleAsync();
    }

    [Test]
    public async Task Registrarse_PasswordsDistintas_MuestraError()
    {
        await Page.GotoAsync("/Registrarse");

        await RellenarFormularioAsync(EmailUnico(), PasswordPrueba, "Distinta1234");
        await BotonCrearCuenta.ClickAsync();

        // Mensaje del [Compare] de ConfirmarPassword
        await Expect(Page.GetByText("Las contraseñas no coinciden")).ToBeVisibleAsync();
    }

    [Test, Category(CategoriaVideo)] // vídeo guardado siempre
    public async Task Registrarse_DatosCorrectos_CreaCuentaEIniciaSesion()
    {
        await Page.GotoAsync("/Registrarse");

        await RellenarFormularioAsync(EmailUnico(), PasswordPrueba, PasswordPrueba);
        await BotonCrearCuenta.ClickAsync();

        // Redirige al Index con el TempData["Exito"] y ya con sesión iniciada
        await Expect(Page).ToHaveURLAsync(UrlIndex);
        await Expect(Page.GetByText("Cuenta creada. ¡Bienvenido/a, Ana!")).ToBeVisibleAsync();
        await Expect(BotonLogOut).ToBeVisibleAsync();

        // La cuenta se crea SIEMPRE como User: no debe ver opciones de Admin
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Nuevo Funko" })).Not.ToBeVisibleAsync();
    }

    [Test]
    public async Task Registrarse_EmailYaRegistrado_MuestraError()
    {
        // Preparación: registramos un usuario y cerramos sesión
        var email = await RegistrarUsuarioNuevoAsync();
        await BotonLogOut.ClickAsync();

        // Acción: intentamos registrar otra cuenta con el MISMO email
        await Page.GotoAsync("/Registrarse");
        await RellenarFormularioAsync(email, PasswordPrueba, PasswordPrueba);
        await BotonCrearCuenta.ClickAsync();

        // UsuarioError.EmailDuplicado (ConflictError) se muestra en el campo Email
        await Expect(Page.GetByText($"Ya existe un usuario con el email '{email}'")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Registrarse"));
    }

    [Test]
    public async Task Registrarse_ConSesionIniciada_RedirigeAlIndex()
    {
        await RegistrarUsuarioNuevoAsync();

        await Page.GotoAsync("/Registrarse");

        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }

    [Test]
    public async Task Registrarse_EnlaceIniciaSesion_LlevaAlLogin()
    {
        await Page.GotoAsync("/Registrarse");

        await Page.GetByRole(AriaRole.Link, new() { Name = "Iniciar sesión" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn$"));
    }
}
