using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de la página /LogIn.
/// Flujo: GET muestra el formulario -> POST valida credenciales -> crea la cookie y redirige.
/// </summary>
[TestFixture]
public class TestPageLogIn : FunkosPageTest
{
    private const string UsuarioEmail = "usuario@funkos.com";
    private const string UsuarioPassword = "User1234";
    [Test]
    public async Task LogIn_MuestraElFormulario()
    {
        await Page.GotoAsync("/LogIn");

        // Comprobamos lo que ve el usuario: título y campos
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Iniciar sesión" })).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Email")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Contraseña")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Recordarme")).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogIn_CamposVacios_MuestraErroresDeValidacion()
    {
        await Page.GotoAsync("/LogIn");

        // Sin rellenar nada: la validación de cliente frena el envío y muestra los mensajes de los [Required]
        await Page.GetByRole(AriaRole.Button, new() { Name = "Entrar" }).ClickAsync();

        await Expect(Page.GetByText("El email es obligatorio")).ToBeVisibleAsync();
        await Expect(Page.GetByText("La contraseña es obligatoria")).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogIn_EmailConFormatoIncorrecto_MuestraError()
    {
        await Page.GotoAsync("/LogIn");

        await Page.GetByLabel("Email").FillAsync("esto-no-es-un-email");
        await Page.GetByLabel("Contraseña").FillAsync("loquesea123");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Entrar" }).ClickAsync();

        // Mensaje del [EmailAddress] de LoginInput
        await Expect(Page.GetByText("Debe ser un email válido")).ToBeVisibleAsync();
    }

    [Test]
    public async Task LogIn_CredencialesIncorrectas_MuestraMensajeGenerico()
    {
        // Email con formato válido (pasa la validación) pero que no existe en la BD
        await IniciarSesionAsync("noexiste@ejemplo.com", "ContraseñaFalsa123");

        // El servidor devuelve la misma página con el error de UsuarioError.CredencialesIncorrectas()
        await Expect(Page.GetByText("Email o contraseña incorrectos")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn"));
        await Expect(BotonLogOut).Not.ToBeVisibleAsync();
    }

    [Test, Category(CategoriaVideo)] // vídeo guardado siempre
    public async Task LogIn_CredencialesCorrectas_IniciaSesionYRedirigeAlIndex()
    {
        // Preparación: creamos un usuario nuevo y cerramos su sesión
        var email = await RegistrarUsuarioNuevoAsync("Login");
        await BotonLogOut.ClickAsync();
        await Expect(EnlaceLogIn).ToBeVisibleAsync();

        // Acción: iniciar sesión con ese usuario
        await IniciarSesionAsync(email, PasswordPrueba);

        // Resultado: Index + mensaje de TempData["Exito"] + menú de usuario autenticado
        await Expect(Page).ToHaveURLAsync(UrlIndex);
        await Expect(Page.GetByText("Bienvenido/a, Login")).ToBeVisibleAsync();
        await Expect(BotonLogOut).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Mi zona" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task PaginaProtegida_SinSesion_RedirigeAlLoginConReturnUrl()
    {
        // /MiZona exige estar autenticado (AuthorizePage en Program.cs)
        await Page.GotoAsync("/MiZona");

        // El middleware de cookies nos manda a LoginPath con ?ReturnUrl=%2FMiZona
        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn\\?ReturnUrl=%2FMiZona"));
    }

    [Test]
    public async Task LogIn_ConReturnUrl_VuelveALaPaginaQueSePedia()
    {
        var email = await RegistrarUsuarioNuevoAsync();
        await BotonLogOut.ClickAsync();

        // Pedimos una página protegida -> el middleware nos manda al login con ?ReturnUrl=%2FMiZona
        await Page.GotoAsync("/MiZona");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Contraseña").FillAsync(PasswordPrueba);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Entrar" }).ClickAsync();

        // Tras el login, LocalRedirect(ReturnUrl) nos devuelve a /MiZona
        await Expect(Page).ToHaveURLAsync(new Regex("/MiZona$"));
    }

    [Test]
    public async Task LogIn_ConSesionIniciada_RedirigeAlIndex()
    {
        await RegistrarUsuarioNuevoAsync();

        // OnGet(): si ya hay sesión, no tiene sentido volver a iniciarla
        await Page.GotoAsync("/LogIn");

        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }
}
