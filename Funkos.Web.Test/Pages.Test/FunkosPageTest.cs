using Microsoft.Playwright;
using NUnit.Framework.Interfaces; // TestStatus (Passed, Failed, Skipped...)

namespace Funkos.Web.Test.Pages.Test;

/// <summary>
/// Clase base de TODOS los tests E2E de la web.
/// Hereda de PageTest (Microsoft.Playwright.NUnit): antes de cada test abre un navegador
/// con un contexto NUEVO (sin cookies, sin sesión) y nos deja listo "Page".
///
/// REQUISITOS para que los tests pasen:
///   1. PostgreSQL arrancado (Docker) y la API (ApiBaseUrl) arrancada.
///   2. Funkos.Web arrancada con el perfil "http" (http://localhost:5245).
///   3. Para los tests de Admin: variables de entorno FUNKOS_ADMIN_EMAIL y FUNKOS_ADMIN_PASSWORD
///      (las mismas credenciales que AdminSeed). Si no están, esos tests se marcan como ignorados.
/// </summary>
public abstract class FunkosPageTest : PageTest
{
    /// <summary>
    /// URL de la web. Se puede cambiar con la variable de entorno FUNKOS_BASE_URL
    /// (por ejemplo para usar el perfil https).
    /// </summary>
    protected static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("FUNKOS_BASE_URL") ?? "http://localhost:5245";

    /// <summary>Contraseña de los usuarios de prueba que crean los tests (cumple la regla: 8+ caracteres, letra y número).</summary>
    protected const string PasswordPrueba = "Prueba1234";

    // ---------------------------------------------------------------------
    // Evidencias de los tests: vídeos y fotos
    // ---------------------------------------------------------------------

    /// <summary>
    /// Categoría de NUnit para los tests cuyo vídeo se guarda SIEMPRE (pase o falle).
    /// Uso: [Test, Category(CategoriaVideo)] encima del test.
    /// </summary>
    protected const string CategoriaVideo = "Video";

    /// <summary>Carpeta raíz de las evidencias: bin/Debug/net10.0/evidencias</summary>
    private static string CarpetaEvidencias =>
        Path.Combine(TestContext.CurrentContext.WorkDirectory, "evidencias");

    /// <summary>
    /// Opciones del contexto del navegador. Con BaseURL podemos escribir rutas relativas: GotoAsync("/LogIn").
    /// RecordVideoDir hace que Playwright grabe en vídeo (.webm) TODO lo que pasa en la página.
    /// Se graban todos los tests; luego, en GuardarEvidenciasAsync, decidimos qué vídeos se quedan.
    /// </summary>
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = BaseUrl,
        RecordVideoDir = Path.Combine(CarpetaEvidencias, "videos-temporales"),
        RecordVideoSize = new RecordVideoSize { Width = 1280, Height = 720 }
    };

    /// <summary>
    /// Se ejecuta DESPUÉS de cada test y ANTES del [TearDown] de PageTest (NUnit ejecuta
    /// primero el TearDown de la clase hija y luego el de la base, que es quien cierra el contexto).
    ///   - Foto: se hace SIEMPRE, en todos los tests (estado final de la página).
    ///   - Vídeo: se guarda si el test tiene [Category(CategoriaVideo)] o si ha fallado; si no, se borra.
    /// </summary>
    [TearDown]
    public async Task GuardarEvidenciasAsync()
    {
        var test = TestContext.CurrentContext.Test;
        var resultado = TestContext.CurrentContext.Result.Outcome.Status; // Passed, Failed, Skipped...

        // Nombre de archivo: Clase_Test_Resultado (ej.: TestPageLogIn_LogIn_MuestraElFormulario_Passed)
        var clase = test.ClassName?.Split('.').Last() ?? "Test";
        var nombre = LimpiarNombreArchivo($"{clase}_{test.Name}_{resultado}");

        // 1) FOTO del resultado, en todos los tests
        var rutaFoto = Path.Combine(CarpetaEvidencias, "capturas", $"{nombre}.png");
        await Page.ScreenshotAsync(new() { Path = rutaFoto, FullPage = true }); // crea la carpeta si no existe
        TestContext.AddTestAttachment(rutaFoto); // queda adjunta al resultado del test (Rider la muestra)

        // 2) VÍDEO: Playwright solo termina de escribir el .webm al CERRAR el contexto.
        //    Por eso lo cerramos nosotros aquí (el TearDown de PageTest lo volverá a intentar sin problema).
        var video = Page.Video; // null si no hubiera RecordVideoDir
        await Context.CloseAsync();
        if (video is null) return;

        var rutaTemporal = await video.PathAsync(); // Playwright le pone un nombre aleatorio
        var guardarSiempre = test.Properties["Category"].Contains(CategoriaVideo);
        var haFallado = resultado == TestStatus.Failed;

        if (guardarSiempre || haFallado)
        {
            // Lo movemos a una carpeta definitiva con un nombre que se entienda
            var carpetaVideos = Path.Combine(CarpetaEvidencias, "videos");
            Directory.CreateDirectory(carpetaVideos);
            var rutaVideo = Path.Combine(carpetaVideos, $"{nombre}.webm");
            File.Move(rutaTemporal, rutaVideo, overwrite: true);
            TestContext.AddTestAttachment(rutaVideo);
        }
        else
        {
            File.Delete(rutaTemporal); // test normal que ha pasado: el vídeo no hace falta
        }
    }

    /// <summary>Quita los caracteres que Windows no permite en un nombre de archivo (", :, ?, ...).</summary>
    private static string LimpiarNombreArchivo(string nombre) =>
        string.Concat(nombre.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

    // ---------------------------------------------------------------------
    // Localizadores comunes (el botón "Cerrar sesión" del menú solo aparece con sesión iniciada).
    // Se buscan dentro del <header>: en /LogOut la página tiene OTRO botón "Cerrar sesión" y chocarían (strict mode)
    // ---------------------------------------------------------------------

    /// <summary>Botón "Cerrar sesión" del menú superior.</summary>
    protected ILocator BotonLogOut => Page.Locator("header").GetByRole(AriaRole.Button, new() { Name = "Cerrar sesión" });

    /// <summary>Enlace "Login" del menú superior.</summary>
    protected ILocator EnlaceLogIn => Page.Locator("header").GetByRole(AriaRole.Link, new() { Name = "Login" });

    /// <summary>
    /// Regex que comprueba que estamos en el Index (la raíz "/", con o sin query string).
    /// RedirectToPage("/Index") redirige a "/", no a "/Index".
    /// </summary>
    protected static Regex UrlIndex => new($"^{Regex.Escape(BaseUrl)}/(\\?.*)?$");

    // ---------------------------------------------------------------------
    // Ayudantes para no repetir pasos en cada test
    // ---------------------------------------------------------------------

    /// <summary>Genera un email único para que cada test use un usuario distinto.</summary>
    protected static string EmailUnico() => $"test_{Guid.NewGuid():N}@ejemplo.com";

    /// <summary>
    /// Registra un usuario NUEVO (rol User) desde la página /Registrarse.
    /// Al terminar, la web inicia sesión automáticamente con ese usuario.
    /// Devuelve el email usado.
    /// </summary>
    protected async Task<string> RegistrarUsuarioNuevoAsync(string nombre = "Usuario")
    {
        var email = EmailUnico();

        await Page.GotoAsync("/Registrarse");
        await Page.GetByLabel("Nombre").FillAsync(nombre);
        await Page.GetByLabel("Apellido").FillAsync("Prueba");
        await Page.GetByLabel("Email").FillAsync(email);
        // Exact = true: "Contraseña" no debe coincidir también con "Repite la contraseña"
        await Page.GetByLabel("Contraseña", new() { Exact = true }).FillAsync(PasswordPrueba);
        await Page.GetByLabel("Repite la contraseña").FillAsync(PasswordPrueba);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Crear cuenta" }).ClickAsync();

        // Esperamos a que el registro termine (el menú ya muestra "Cerrar sesión")
        await Expect(BotonLogOut).ToBeVisibleAsync();
        return email;
    }

    /// <summary>Rellena y envía el formulario de /LogIn.</summary>
    protected async Task IniciarSesionAsync(string email, string password)
    {
        await Page.GotoAsync("/LogIn");
        await Page.GetByLabel("Email").FillAsync(email);
        await Page.GetByLabel("Contraseña").FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Entrar" }).ClickAsync();
    }

    /// <summary>
    /// Inicia sesión como Admin con las credenciales de las variables de entorno.
    /// Si no están definidas, el test se IGNORA (no falla): las credenciales nunca van en el código.
    /// </summary>
    protected async Task IniciarSesionComoAdminAsync()
    {
        var email = Environment.GetEnvironmentVariable("FUNKOS_ADMIN_EMAIL");
        var password = Environment.GetEnvironmentVariable("FUNKOS_ADMIN_PASSWORD");

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            Assert.Ignore("Define FUNKOS_ADMIN_EMAIL y FUNKOS_ADMIN_PASSWORD para ejecutar los tests de Admin");

        await IniciarSesionAsync(email!, password!);
        await Expect(BotonLogOut).ToBeVisibleAsync();
    }

    // ---------------------------------------------------------------------
    // Ayudantes de Funkos (para los tests de Admin: Nuevo, Editar, Eliminar)
    // ---------------------------------------------------------------------

    /// <summary>Nombre único para que los Funkos de prueba no choquen entre sí ni con los reales.</summary>
    protected static string NombreFunkoUnico() => $"Test Funko {Guid.NewGuid().ToString("N")[..8]}";

    /// <summary>
    /// Rellena el formulario de /nuevo o /editar (tienen los mismos campos).
    /// En los desplegables elige la primera opción real (la 0 es "-- Selecciona --").
    /// </summary>
    protected async Task RellenarFormularioFunkoAsync(string nombre, string precio, string stock)
    {
        await Page.GetByLabel("Nombre").FillAsync(nombre);
        await Page.GetByLabel("Precio").FillAsync(precio); // con punto decimal: la web usa "." (ver Program.cs)
        await Page.GetByLabel("Stock").FillAsync(stock);

        var categorias = Page.GetByLabel("Categoría");
        var proveedores = Page.GetByLabel("Proveedor");
        if (await categorias.Locator("option").CountAsync() < 2 || await proveedores.Locator("option").CountAsync() < 2)
            Assert.Ignore("Hacen falta al menos una categoría y un proveedor en la BD");

        await categorias.SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await proveedores.SelectOptionAsync(new SelectOptionValue { Index = 1 });
    }

    /// <summary>Crea un Funko desde /nuevo (hay que haber iniciado sesión como Admin antes).</summary>
    protected async Task CrearFunkoAsync(string nombre)
    {
        await Page.GotoAsync("/nuevo");
        await RellenarFormularioFunkoAsync(nombre, "19.99", "5");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Crear Funko" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(UrlIndex);
    }

    /// <summary>Busca en el Index por nombre (el filtro "Name" del formulario de búsqueda).</summary>
    protected async Task BuscarEnIndexAsync(string nombre)
    {
        await Page.GotoAsync($"/?Name={Uri.EscapeDataString(nombre)}");
    }

    /// <summary>La tarjeta (.card) del Index que contiene ese nombre.</summary>
    protected ILocator TarjetaFunko(string nombre) =>
        Page.Locator(".card").Filter(new() { HasText = nombre });
}
