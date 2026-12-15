using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Tests E2E de /MiZona: el usuario autenticado ve y edita SUS PROPIOS datos.
/// Flujo: GET carga el perfil desde la BD -> POST guarda -> Post-Redirect-Get con TempData["Exito"].
/// </summary>
[TestFixture]
public class TestPageMiZona : FunkosPageTest
{
    private ILocator BotonGuardar => Page.GetByRole(AriaRole.Button, new() { Name = "Guardar cambios" });

    [Test]
    public async Task MiZona_SinSesion_RedirigeAlLogin()
    {
        await Page.GotoAsync("/MiZona");

        await Expect(Page).ToHaveURLAsync(new Regex("/LogIn\\?ReturnUrl=%2FMiZona"));
    }

    [Test]
    public async Task MiZona_ConSesion_MuestraLosDatosDelUsuario()
    {
        var email = await RegistrarUsuarioNuevoAsync("Perfil");

        await Page.GotoAsync("/MiZona");

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Mi zona" })).ToBeVisibleAsync();
        // El formulario viene relleno con los datos del usuario de la cookie
        await Expect(Page.GetByLabel("Nombre")).ToHaveValueAsync("Perfil");
        await Expect(Page.GetByLabel("Apellido")).ToHaveValueAsync("Prueba");
        await Expect(Page.GetByLabel("Email")).ToHaveValueAsync(email);
        // Se muestra el rol (un usuario registrado siempre es User)
        await Expect(Page.GetByText("User", new() { Exact = true })).ToBeVisibleAsync();
    }

    [Test]
    public async Task MiZona_EnlaceDelMenu_LlevaAMiZona()
    {
        await RegistrarUsuarioNuevoAsync();

        await Page.GetByRole(AriaRole.Link, new() { Name = "Mi Zona" }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/MiZona$"));
    }

    [Test]
    public async Task MiZona_CambiarNombre_GuardaLosDatos()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/MiZona");

        await Page.GetByLabel("Nombre").FillAsync("NombreNuevo");
        await BotonGuardar.ClickAsync();

        // Post-Redirect-Get: volvemos a /MiZona con el mensaje y el dato ya guardado
        await Expect(Page.GetByText("Tus datos se han actualizado correctamente")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Nombre")).ToHaveValueAsync("NombreNuevo");
    }

    [Test]
    public async Task MiZona_NombreVacio_MuestraError()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/MiZona");

        await Page.GetByLabel("Nombre").FillAsync("");
        await BotonGuardar.ClickAsync();

        await Expect(Page.GetByText("El nombre es obligatorio")).ToBeVisibleAsync();
    }

    [Test]
    public async Task MiZona_PasswordActualIncorrecta_MuestraError()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/MiZona");

        await Page.GetByLabel("Contraseña actual").FillAsync("NoEsLaMia123");
        await Page.GetByLabel("Nueva contraseña", new() { Exact = true }).FillAsync("NuevaClave123");
        await Page.GetByLabel("Repetir nueva contraseña").FillAsync("NuevaClave123");
        await BotonGuardar.ClickAsync();

        // UsuarioError.PasswordActualIncorrecta(): se marca en el campo "Contraseña actual"
        await Expect(Page.GetByText("La contraseña actual no es correcta")).ToBeVisibleAsync();
    }

    [Test]
    public async Task MiZona_NuevasPasswordsDistintas_MuestraError()
    {
        await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/MiZona");

        await Page.GetByLabel("Contraseña actual").FillAsync(PasswordPrueba);
        await Page.GetByLabel("Nueva contraseña", new() { Exact = true }).FillAsync("NuevaClave123");
        await Page.GetByLabel("Repetir nueva contraseña").FillAsync("OtraClave123");
        await BotonGuardar.ClickAsync();

        await Expect(Page.GetByText("Las contraseñas no coinciden")).ToBeVisibleAsync();
    }

    [Test]
    public async Task MiZona_CambiarPassword_PermiteEntrarConLaNueva()
    {
        const string nuevaPassword = "NuevaClave123";
        var email = await RegistrarUsuarioNuevoAsync();
        await Page.GotoAsync("/MiZona");

        await Page.GetByLabel("Contraseña actual").FillAsync(PasswordPrueba);
        await Page.GetByLabel("Nueva contraseña", new() { Exact = true }).FillAsync(nuevaPassword);
        await Page.GetByLabel("Repetir nueva contraseña").FillAsync(nuevaPassword);
        await BotonGuardar.ClickAsync();

        await Expect(Page.GetByText("Tus datos y tu contraseña se han actualizado correctamente")).ToBeVisibleAsync();

        // Comprobación final: cerramos sesión y entramos con la contraseña NUEVA
        await BotonLogOut.ClickAsync();
        await IniciarSesionAsync(email, nuevaPassword);

        await Expect(BotonLogOut).ToBeVisibleAsync();
    }
}
