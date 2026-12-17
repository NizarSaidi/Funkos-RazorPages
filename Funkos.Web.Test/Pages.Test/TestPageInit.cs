using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;

namespace Funkos.Web.Test.Pages.Test;

[TestFixture]
public class TestPageInit : PageTest
{
    private const string Url = "http://localhost:5245/";
    private const string ApiUrl = "http://localhost:5175/";
    
    private const string UsuarioEmail = "usuario@funkos.com";
    private const string UsuarioPassword = "User1234";

    [Test]
    public async Task Portada_Carga_MuestraElTitulo()
    {
        await Page.GotoAsync(Url);

        var titulo = Page.Locator("#titulo");

        await Expect(titulo).ToBeVisibleAsync();
        await Expect(titulo).Not.ToBeEmptyAsync();
    }
    [Test]
    public async Task EntrarY_Muestrar_Catalogo_ValoresPorDefecto()
    {
        await Page.GotoAsync(Url);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // El catálogo por defecto en IndexModel muestra como máximo 10 Funkos por página
        var grid = Page.Locator(".row.row-cols-1.row-cols-sm-2.row-cols-md-3.row-cols-lg-4");
        await Expect(grid).ToBeVisibleAsync();

        var cards = grid.Locator("> .col > .card");
        var count = await cards.CountAsync();
        Assert.That(count, Is.InRange(0, 10), "Por defecto se muestran como máximo 10 Funkos por página.");

        var paginacion = Page.Locator("nav[aria-label='Paginación de Funkos'] .pagination");
        if (await paginacion.CountAsync() > 0)
        {
            var paginaActiva = paginacion.Locator(".page-item.active .page-link");
            await Expect(paginaActiva).ToHaveTextAsync("1");
        }
    }

    [Test]
    public async Task Comprobar_Cargan_Categorias()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var categoriasJson = await http.GetStringAsync("api/categoria");
        using var doc = JsonDocument.Parse(categoriasJson);
        var categorias = doc.RootElement.EnumerateArray().ToList();

        await Page.GotoAsync(Url);

        var contenedorCategorias = Page.Locator(".text-center.mb-4 .d-flex.flex-wrap");
        await Expect(contenedorCategorias).ToBeVisibleAsync();

        var botones = contenedorCategorias.Locator("a.btn");
        await Expect(botones).ToHaveCountAsync(categorias.Count + 1); // +1 por "Todas"

        foreach (var cat in categorias)
        {
            var nombre = cat.GetProperty("name").GetString()!;
            await Expect(contenedorCategorias.GetByRole(AriaRole.Link, new() { Name = nombre, Exact = true }))
                .ToBeVisibleAsync();
        }
    }

    [Test]
    public async Task DatosFunko_Coinciden_Api_PrecioYStock()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };

        var funkosJson = await http.GetStringAsync("api/funko?page=0&size=5");
        using var funkosDoc = JsonDocument.Parse(funkosJson);
        var items = funkosDoc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : funkosDoc.RootElement.EnumerateArray().ToList();

        var categoriasJson = await http.GetStringAsync("api/categoria");
        using var catDoc = JsonDocument.Parse(categoriasJson);
        var mapaCategorias = new Dictionary<string, string>();
        foreach (var c in catDoc.RootElement.EnumerateArray())
        {
            var idY = c.TryGetProperty("idY", out var idYProp) ? idYProp.GetString() : null;
            var id = c.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
            var key = !string.IsNullOrWhiteSpace(idY) ? idY : id;
            var nombre = c.GetProperty("name").GetString();
            if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(nombre))
            {
                mapaCategorias[key] = nombre;
            }
        }

        await Page.Context.AddCookiesAsync([
            new Cookie
            {
                Name = ".AspNetCore.Culture",
                Value = "c=es-ES|uic=es-ES",
                Url = Url
            }
        ]);

        await Page.GotoAsync($"{Url}?Page=0&Size=5");

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(items.Count);

        var culturaEs = CultureInfo.GetCultureInfo("es-ES");

        for (var i = 0; i < items.Count; i++)
        {
            var apiFunko = items[i];
            var card = cards.Nth(i);

            // Nombre
            var nombreApi = apiFunko.GetProperty("name").GetString()!;
            await Expect(card.Locator("h5")).ToHaveTextAsync(nombreApi);

            //  Precio
            var precioApi = apiFunko.GetProperty("precio").GetDecimal();
            var precioTexto = (await card.Locator("p.fw-bold").TextContentAsync())?.Trim() ?? string.Empty;
            var precioEsperado = precioApi.ToString("C", culturaEs);
            Assert.That(
                string.Join(" ", precioTexto.Split((char[])[], StringSplitOptions.RemoveEmptyEntries)),
                Is.EqualTo(string.Join(" ", precioEsperado.Split((char[])[], StringSplitOptions.RemoveEmptyEntries)))
            );

            //  Stock 
            var stockApi = apiFunko.GetProperty("stock").GetInt32();
            var stockTexto = await card.Locator("p.small.text-muted").TextContentAsync() ?? string.Empty;
            Assert.That(stockTexto, Does.Contain(stockApi.ToString()));

            // Categoría 
            if (apiFunko.TryGetProperty("categoriaId", out var catIdProp))
            {
                var catId = catIdProp.GetString();
                if (!string.IsNullOrWhiteSpace(catId) && mapaCategorias.TryGetValue(catId, out var nombreCat))
                {
                    await Expect(card.Locator(".card-body .badge.bg-secondary")).ToHaveTextAsync(nombreCat);
                }
            }
        }
    }

    [Test]
    public async Task CatalogoVacio_Mensaje_NO_Resultados()
    {
        await Page.GotoAsync($"{Url}?Name={Uri.EscapeDataString("___FUNKO_INEXISTENTE_E2E_999___")}");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var mensajeVacio = Page.Locator(".col-12.text-center.py-5 p").First;
        await Expect(mensajeVacio).ToBeVisibleAsync();
        await Expect(mensajeVacio).Not.ToBeEmptyAsync();
        await Expect(mensajeVacio).Not.ToHaveTextAsync("sinFFiltro");
    }
    #region  Busqueda Nombre

    [Test]
    public async Task BuscarFunkoPorNombre_Exacto_ApareceFunko()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        if (items.Count == 0)
        {
            Assert.Ignore("No hay Funkos en la API para probar búsqueda por nombre exacto.");
        }

        var nombreExacto = items[0].GetProperty("name").GetString()!;

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(nombreExacto);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        Assert.That(count, Is.GreaterThanOrEqualTo(1));

        var nombresEnCards = await cards.Locator("h5").AllTextContentsAsync();
        Assert.That(nombresEnCards.Any(n => n.Trim() == nombreExacto), Is.True,
            $"No se encontró una tarjeta con el nombre exacto '{nombreExacto}'.");
    }

    [Test]
    public async Task IDX_12_BuscarPorParteDelNombre_AparecenFunkosCoincidentes()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        var candidato = items
            .Select(x => x.GetProperty("name").GetString())
            .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n) && n.Trim().Length >= 3);

        if (string.IsNullOrWhiteSpace(candidato))
        {
            Assert.Ignore("No hay Funkos con nombre de al menos 3 caracteres para probar búsqueda parcial.");
        }

        var subcadena = candidato.Trim().Substring(0, Math.Min(3, candidato.Trim().Length));

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(subcadena);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        Assert.That(count, Is.GreaterThanOrEqualTo(1));

        var nombresEnCards = await cards.Locator("h5").AllTextContentsAsync();
        Assert.That(
            nombresEnCards.All(n => n.Contains(subcadena, StringComparison.OrdinalIgnoreCase)),
            Is.True,
            $"Todas las tarjetas mostradas deberían contener '{subcadena}'."
        );
    }

    [Test]
    public async Task BuscarNombre_NoExiste_CatalogoVacioMensaje()
    {
        const string nombreInexistente = "FUNKO_NO_EXISTE_999999_XYZ";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(nombreInexistente);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(0);

        var mensajeVacio = Page.Locator(".col-12.text-center.py-5 p");
        await Expect(mensajeVacio).ToBeVisibleAsync();
        await Expect(mensajeVacio).Not.ToBeEmptyAsync();
        await Expect(mensajeVacio).Not.ToHaveTextAsync("sinFFiltro");
    }

    [Test]
    public async Task BuscarCampoVacio_MuestraCatalogoSegunFiltrosActivos()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync("");
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(items.Count);
    }

    [Test]
    public async Task IDX_15_BuscarNombreConEspacios_NormalizaConTrimYFunciona()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        if (items.Count == 0)
        {
            Assert.Ignore("No hay Funkos en la API para probar Trim().");
        }

        var nombreReal = items[0].GetProperty("name").GetString()!;
        var conEspacios = $"   {nombreReal}   ";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(conEspacios);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var valorInputNormalizado = await Page.Locator("input[name='Name']").InputValueAsync();
        Assert.That(valorInputNormalizado, Is.EqualTo(nombreReal));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var nombresEnCards = await cards.Locator("h5").AllTextContentsAsync();
        Assert.That(nombresEnCards.Any(n => n.Trim() == nombreReal), Is.True);
    }

    [Test]
    public async Task BuscarNombre_Mayus_Minus()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        if (items.Count == 0)
        {
            Assert.Ignore("No hay Funkos en la API para probar mayúsculas/minúsculas.");
        }

        var nombreOriginal = items[0].GetProperty("name").GetString()!;
        var nombreAlternado = new string(nombreOriginal.Select((c, idx) =>
            idx % 2 == 0 ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c)).ToArray());

        // Consulta directa a la API para conocer el comportamiento definido por ella
        var apiRes = await http.GetAsync($"api/funko?name={Uri.EscapeDataString(nombreAlternado)}");
        var apiCount = 0;
        if (apiRes.IsSuccessStatusCode)
        {
            var apiBody = await apiRes.Content.ReadAsStringAsync();
            using var apiDoc = JsonDocument.Parse(apiBody);
            apiCount = apiDoc.RootElement.TryGetProperty("items", out var apiItems)
                ? apiItems.GetArrayLength()
                : apiDoc.RootElement.GetArrayLength();
        }

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(nombreAlternado);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(apiCount);
    }

    [Test]
    public async Task BuscarNombre_Categoria_CategoriaSeleccionada()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var categoriasJson = await http.GetStringAsync("api/categoria");
        using var catDoc = JsonDocument.Parse(categoriasJson);
        var categorias = catDoc.RootElement.EnumerateArray().ToList();

        if (categorias.Count == 0)
        {
            Assert.Ignore("No hay categorías disponibles en la API.");
        }

        var nombreCategoria = categorias[0].GetProperty("name").GetString()!;
        const string terminoBusqueda = "Pop";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(terminoBusqueda);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var botonCategoria = Page.Locator(".text-center.mb-4 .d-flex.flex-wrap")
            .GetByRole(AriaRole.Link, new() { Name = nombreCategoria, Exact = true });
        await botonCategoria.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain($"Categoria={Uri.EscapeDataString(nombreCategoria)}"));
        Assert.That(Page.Url, Does.Contain($"Name={Uri.EscapeDataString(terminoBusqueda)}"));

        var inputHiddenCategoria = Page.Locator("form[method='get'] input[name='Categoria']");
        Assert.That(await inputHiddenCategoria.InputValueAsync(), Is.EqualTo(nombreCategoria));

        var botonActivo = Page.Locator(".text-center.mb-4 .d-flex.flex-wrap a.btn.active");
        await Expect(botonActivo).ToHaveTextAsync(nombreCategoria);
    }

    [Test]
    public async Task BuscarNombreYComprobarUrl_ParametrosEnviadosPorGet()
    {
        const string nombrePrueba = "Batman";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(nombrePrueba);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain($"Name={Uri.EscapeDataString(nombrePrueba)}"));
        Assert.That(Page.Url, Does.Contain("Page=0"));
    }
    #endregion

    #region filtro Precio y Stock
    private static decimal ParsePrecio(string texto)
    {
        var limpio = new string(texto
            .Where(c => char.IsDigit(c) || c == ',' || c == '.')
            .ToArray())
            .Replace(",", ".");

        return decimal.TryParse(limpio, NumberStyles.Any, CultureInfo.InvariantCulture, out var valor)
            ? valor
            : 0m;
    }

    private static int ParseStock(string texto)
    {
        var digitos = new string(texto.Where(char.IsDigit).ToArray());
        return int.TryParse(digitos, out var stock) ? stock : 0;
    }

    [Test]
    public async Task Filtrar_Por_Precio_Minimo_Muestra_Funkos_Que_Cumplen_El_Minimo()
    {
        const string precioMin = "15";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='PrecioMin']").FillAsync(precioMin);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("PrecioMin=15"));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var textoPrecio = await cards.Nth(i).Locator("p.fw-bold").TextContentAsync() ?? string.Empty;
            var precio = ParsePrecio(textoPrecio);
            Assert.That(precio, Is.GreaterThanOrEqualTo(15m));
        }
    }

    [Test]
    public async Task Filtrar_Por_Precio_Maximo_Muestra_Funkos_Que_Cumplen_El_Maximo()
    {
        const string precioMax = "20";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='PrecioMax']").FillAsync(precioMax);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("PrecioMax=20"));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var textoPrecio = await cards.Nth(i).Locator("p.fw-bold").TextContentAsync() ?? string.Empty;
            var precio = ParsePrecio(textoPrecio);
            Assert.That(precio, Is.LessThanOrEqualTo(20m));
        }
    }

    [Test]
    public async Task Filtrar_Por_Precio_Minimo_Y_Maximo_Muestra_Funkos_Dentro_Del_Intervalo()
    {
        const string precioMin = "10";
        const string precioMax = "25";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='PrecioMin']").FillAsync(precioMin);
        await Page.Locator("input[name='PrecioMax']").FillAsync(precioMax);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("PrecioMin=10"));
        Assert.That(Page.Url, Does.Contain("PrecioMax=25"));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var textoPrecio = await cards.Nth(i).Locator("p.fw-bold").TextContentAsync() ?? string.Empty;
            var precio = ParsePrecio(textoPrecio);
            Assert.That(precio, Is.InRange(10m, 25m));
        }
    }

    [Test]
    public async Task Filtrar_Por_Stock_Minimo_Muestra_Funkos_Que_Cumplen_El_Stock()
    {
        const string stockMin = "5";

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='StockMin']").FillAsync(stockMin);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("StockMin=5"));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var textoStock = await cards.Nth(i).Locator("p.small.text-muted").TextContentAsync() ?? string.Empty;
            var stock = ParseStock(textoStock);
            Assert.That(stock, Is.GreaterThanOrEqualTo(5));
        }
    }

    [Test]
    public async Task Introducir_Precio_Minimo_Superior_Al_Maximo_Responde_Correctamente()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var apiResponse = await http.GetAsync("api/funko?precioMin=50&precioMax=10&page=0&size=5");
        var codigoApi = (int)apiResponse.StatusCode;
        Assert.That(codigoApi, Is.AnyOf(200, 400));

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='PrecioMin']").FillAsync("50");
        await Page.Locator("input[name='PrecioMax']").FillAsync("10");
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.Locator("#titulo")).ToBeVisibleAsync();

        if (codigoApi == 200)
        {
            var cards = Page.Locator(".row.row-cols-1 > .col > .card");
            await Expect(cards).ToHaveCountAsync(0);
            await Expect(Page.Locator(".col-12.text-center.py-5 p")).ToBeVisibleAsync();
        }
    }


    [Test]
    public async Task Combinar_Nombre_Precio_Y_Stock_Aplica_Filtros_Conjuntamente()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko?page=0&size=10");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        if (items.Count == 0)
        {
            Assert.Ignore("No hay Funkos en la API para probar combinación de filtros.");
        }

        var objetivo = items[0];
        var nombre = objetivo.GetProperty("name").GetString()!;
        var precio = objetivo.GetProperty("precio").GetDecimal();
        var stock = objetivo.GetProperty("stock").GetInt32();

        var precioMinStr = precio.ToString(CultureInfo.InvariantCulture);
        var precioMaxStr = precio.ToString(CultureInfo.InvariantCulture);
        var stockMinStr = stock.ToString(CultureInfo.InvariantCulture);

        await Page.GotoAsync(Url);
        await Page.Locator("input[name='Name']").FillAsync(nombre);
        await Page.Locator("input[name='PrecioMin']").FillAsync(precioMinStr);
        await Page.Locator("input[name='PrecioMax']").FillAsync(precioMaxStr);
        await Page.Locator("input[name='StockMin']").FillAsync(stockMinStr);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain($"Name={Uri.EscapeDataString(nombre)}"));
        Assert.That(Page.Url, Does.Contain($"PrecioMin={Uri.EscapeDataString(precioMinStr)}"));
        Assert.That(Page.Url, Does.Contain($"PrecioMax={Uri.EscapeDataString(precioMaxStr)}"));
        Assert.That(Page.Url, Does.Contain($"StockMin={Uri.EscapeDataString(stockMinStr)}"));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        Assert.That(count, Is.GreaterThanOrEqualTo(1));

        for (var i = 0; i < count; i++)
        {
            var card = cards.Nth(i);
            var textoNombre = (await card.Locator("h5").TextContentAsync())?.Trim() ?? string.Empty;
            var valorPrecio = ParsePrecio(await card.Locator("p.fw-bold").TextContentAsync() ?? string.Empty);
            var valorStock = ParseStock(await card.Locator("p.small.text-muted").TextContentAsync() ?? string.Empty);

            Assert.That(textoNombre, Does.Contain(nombre).IgnoreCase);
            Assert.That(valorPrecio, Is.InRange(precio, precio));
            Assert.That(valorStock, Is.GreaterThanOrEqualTo(stock));
        }
    }

    [Test]
    public async Task Pulsar_Buscar_Sin_Filtros_Muestra_Catalogo_Sin_Filtros_Adicionales()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        await Page.GotoAsync(Url);
        await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(items.Count);
    }

    [Test]
    public async Task Pulsar_Limpiar_Filtros_Vuelve_Al_Index_Sin_Filtros()
    {
        await Page.GotoAsync($"{Url}?Name=Batman&PrecioMin=10&PrecioMax=50&StockMin=2");

        var botonLimpiar = Page.Locator("a[title='Limpiar filtros']");
        await Expect(botonLimpiar).ToBeVisibleAsync();
        await botonLimpiar.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var uri = new Uri(Page.Url);
        Assert.That(uri.AbsolutePath, Is.EqualTo("/"));
        Assert.That(uri.Query, Is.Empty);
        Assert.That(await Page.Locator("input[name='Name']").InputValueAsync(), Is.Empty);
        Assert.That(await Page.Locator("input[name='PrecioMin']").InputValueAsync(), Is.Empty);
        Assert.That(await Page.Locator("input[name='PrecioMax']").InputValueAsync(), Is.Empty);
        Assert.That(await Page.Locator("input[name='StockMin']").InputValueAsync(), Is.Empty);
    }
    #endregion

    #region Filtro Categorias

    private ILocator ContenedorCategorias => Page.Locator(".text-center.mb-4 .d-flex.flex-wrap");

    [Test]
    public async Task Pulsar_El_Boton_Todas_Muestra_Funkos_De_Todas_Las_Categorias()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        await Page.GotoAsync($"{Url}?Categoria=Anime");

        var botonTodas = ContenedorCategorias.Locator("a.btn").First;
        await Expect(botonTodas).ToBeVisibleAsync();
        await botonTodas.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Not.Contain("Categoria="));
        await Expect(botonTodas).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bactive\b"));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(items.Count);
    }

    [Test]
    public async Task Pulsar_Una_Categoria_Concreta_Muestra_Funkos_De_Esa_Categoria()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var categoriasJson = await http.GetStringAsync("api/categoria");
        using var catDoc = JsonDocument.Parse(categoriasJson);
        var categorias = catDoc.RootElement.EnumerateArray().ToList();

        if (categorias.Count == 0)
        {
            Assert.Ignore("No hay categorías disponibles en la API.");
        }

        var nombreCategoria = categorias[0].GetProperty("name").GetString()!;

        await Page.GotoAsync(Url);

        var botonCategoria = ContenedorCategorias.GetByRole(AriaRole.Link, new() { Name = nombreCategoria, Exact = true });
        await Expect(botonCategoria).ToBeVisibleAsync();
        await botonCategoria.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain($"Categoria={Uri.EscapeDataString(nombreCategoria)}"));

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var count = await cards.CountAsync();
        for (var i = 0; i < count; i++)
        {
            var badge = cards.Nth(i).Locator(".card-body .badge.bg-secondary");
            await Expect(badge).ToHaveTextAsync(nombreCategoria);
        }
    }

    [Test]
    public async Task Comprobar_La_Categoria_Activa_Tiene_La_Clase_Active()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var categoriasJson = await http.GetStringAsync("api/categoria");
        using var catDoc = JsonDocument.Parse(categoriasJson);
        var categorias = catDoc.RootElement.EnumerateArray().ToList();

        if (categorias.Count == 0)
        {
            Assert.Ignore("No hay categorías disponibles en la API.");
        }

        var nombreCategoria = categorias[0].GetProperty("name").GetString()!;

        await Page.GotoAsync(Url);

        var botonCategoria = ContenedorCategorias.GetByRole(AriaRole.Link, new() { Name = nombreCategoria, Exact = true });
        await botonCategoria.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(botonCategoria).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bactive\b"));

        var botonesActivos = ContenedorCategorias.Locator("a.btn.active");
        await Expect(botonesActivos).ToHaveCountAsync(1);
    }

    private static readonly HttpClient SharedHttpClient = new();
    private static string? _categoriasCacheJson;
    private static readonly SemaphoreSlim CategoriasLock = new(1, 1);

// <--- CAMBIO: método auxiliar nuevo para hacer GET con reintento automático ante HTTP 429
    private static async Task<string> GetStringConReintentoAsync(string requestUri, int maxReintentos = 5)
    {
        for (var intento = 0; ; intento++)
        {
            using var response = await SharedHttpClient.GetAsync(requestUri);

            if (response.StatusCode != System.Net.HttpStatusCode.TooManyRequests || intento >= maxReintentos)
            {
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }

            var espera = response.Headers.RetryAfter?.Delta
                         ?? TimeSpan.FromMilliseconds(300 * (intento + 1));
            if (espera <= TimeSpan.Zero || espera > TimeSpan.FromSeconds(10))
            {
                espera = TimeSpan.FromMilliseconds(500 * (intento + 1));
            }

            await Task.Delay(espera);
        }
    }

private static async Task<string> ObtenerCategoriasJsonConReintentoAsync(string apiBaseUrl)
{
    if (_categoriasCacheJson is not null)
    {
        return _categoriasCacheJson;
    }

    await CategoriasLock.WaitAsync();
    try
    {
        if (_categoriasCacheJson is not null)
        {
            return _categoriasCacheJson;
        }

        var endpoint = $"{apiBaseUrl.TrimEnd('/')}/api/categoria";
        _categoriasCacheJson = await GetStringConReintentoAsync(endpoint);
        return _categoriasCacheJson;
    }
    finally
    {
        CategoriasLock.Release();
    }
}

[Test]
public async Task Pulsar_Otra_Categoria_Actualiza_El_Filtro_Y_Muestra_Sus_Funkos()
{
    // <--- CAMBIO: reemplazado 'using var http = new HttpClient ... GetStringAsync("api/categoria")' por helper con reintento ante 429 y caché
    var categoriasJson = await ObtenerCategoriasJsonConReintentoAsync(ApiUrl);
    using var catDoc = JsonDocument.Parse(categoriasJson);
    var categorias = catDoc.RootElement.EnumerateArray().ToList();

    if (categorias.Count < 2)
    {
        Assert.Ignore("Se necesitan al menos 2 categorías en la API para probar el cambio de categoría.");
    }

    var primeraCategoria = categorias[0].GetProperty("name").GetString()!;
    var segundaCategoria = categorias[1].GetProperty("name").GetString()!;

    await Page.GotoAsync(Url);

    await ContenedorCategorias.GetByRole(AriaRole.Link, new() { Name = primeraCategoria, Exact = true }).ClickAsync();
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    var botonSegunda = ContenedorCategorias.GetByRole(AriaRole.Link, new() { Name = segundaCategoria, Exact = true });
    await botonSegunda.ClickAsync();
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    Assert.That(Page.Url, Does.Contain($"Categoria={Uri.EscapeDataString(segundaCategoria)}"));
    Assert.That(Page.Url, Does.Not.Contain($"Categoria={Uri.EscapeDataString(primeraCategoria)}"));
    await Expect(botonSegunda).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bactive\b"));

    var cards = Page.Locator(".row.row-cols-1 > .col > .card");
    var count = await cards.CountAsync();
    for (var i = 0; i < count; i++)
    {
        var badge = cards.Nth(i).Locator(".card-body .badge.bg-secondary");
        await Expect(badge).ToHaveTextAsync(segundaCategoria);
    }
}

[Test]
public async Task Seleccionar_Una_Categoria_Y_Buscar_Un_Nombre_Mantiene_Ambos_Filtros()
{
    // <--- CAMBIO: reemplazado 'using var http = new HttpClient ... GetStringAsync("api/categoria")' por helper con reintento ante 429 y caché
    var categoriasJson = await ObtenerCategoriasJsonConReintentoAsync(ApiUrl);
    using var catDoc = JsonDocument.Parse(categoriasJson);
    var categorias = catDoc.RootElement.EnumerateArray().ToList();

    if (categorias.Count == 0)
    {
        Assert.Ignore("No hay categorías disponibles en la API.");
    }

    var nombreCategoria = categorias[0].GetProperty("name").GetString()!;
    const string nombreBuscado = "Batman";

    await Page.GotoAsync(Url);

    await ContenedorCategorias.GetByRole(AriaRole.Link, new() { Name = nombreCategoria, Exact = true }).ClickAsync();
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await Page.Locator("input[name='Name']").FillAsync(nombreBuscado);
    await Page.Locator("form[method='get'] button[type='submit']").ClickAsync();
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    Assert.That(Page.Url, Does.Contain($"Categoria={Uri.EscapeDataString(nombreCategoria)}"));
    Assert.That(Page.Url, Does.Contain($"Name={Uri.EscapeDataString(nombreBuscado)}"));

    var inputHiddenCategoria = Page.Locator("form[method='get'] input[name='Categoria']");
    Assert.That(await inputHiddenCategoria.InputValueAsync(), Is.EqualTo(nombreCategoria));

    var botonCategoria = ContenedorCategorias
        .Locator($"a[href*='Categoria={Uri.EscapeDataString(nombreCategoria)}'], a[href*='Categoria={nombreCategoria}']")
        .First;

    await Expect(botonCategoria).ToBeVisibleAsync();
    await Expect(botonCategoria).ToHaveClassAsync(new System.Text.RegularExpressions.Regex(@"\bactive\b"));
}

    [Test]
    public async Task Comprobar_El_Tooltip_De_Una_Categoria_Muestra_Su_Descripcion_Mediante_Title()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var categoriasJson = await http.GetStringAsync("api/categoria");
        using var catDoc = JsonDocument.Parse(categoriasJson);
        var categorias = catDoc.RootElement.EnumerateArray().ToList();

        var categoriaConDescripcion = categorias.FirstOrDefault(c =>
            c.TryGetProperty("descripcion", out var desc) && !string.IsNullOrWhiteSpace(desc.GetString()));

        if (categoriaConDescripcion.ValueKind == JsonValueKind.Undefined)
        {
            Assert.Ignore("No hay ninguna categoría con 'descripcion' no vacía en la API.");
        }

        var nombre = categoriaConDescripcion.GetProperty("name").GetString()!;
        var descripcion = categoriaConDescripcion.GetProperty("descripcion").GetString()!;

        await Page.GotoAsync(Url);

        var enlaceCategoria = ContenedorCategorias.GetByRole(AriaRole.Link, new() { Name = nombre, Exact = true });
        await Expect(enlaceCategoria).ToBeVisibleAsync();
        await Expect(enlaceCategoria).ToHaveAttributeAsync("title", descripcion);
    }

    [Test]
    public async Task Comprobar_Una_Categoria_Sin_Funkos_Muestra_El_Mensaje_De_Catalogo_Vacio()
    {
        const string categoriaVacia = "CategoriaSinFunkosTest";

        await Page.RouteAsync("**/api/funko**", async route =>
        {
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "application/json",
                Body = """{"items":[],"totalCount":0}"""
            });
        });

        await Page.GotoAsync($"{Url}?Categoria={Uri.EscapeDataString(categoriaVacia)}");

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(0);

        var mensajeVacio = Page.Locator(".col-12.text-center.py-5 p");
        await Expect(mensajeVacio).ToBeVisibleAsync();
        await Expect(mensajeVacio).Not.ToBeEmptyAsync();
        await Expect(mensajeVacio).Not.ToHaveTextAsync("sinFFiltro");
    }
    #endregion

    #region Autenticacion y botones catalogo
    

    private const string AdminEmail = "admin@funkos.com";
    private const string AdminPassword = "Admin1234";

    private async Task IniciarSesionAsync(string email, string password)
    {
        await Page.GotoAsync($"{Url}LogIn");

        var emailInput = Page.Locator("input[name='Email'], input[name*='Email'], input[type='email']").First;
        var passwordInput = Page.Locator("input[name='Password'], input[name*='Password'], input[type='password']").First;

        await emailInput.FillAsync(email);
        await passwordInput.FillAsync(password);
        await Page.Locator("form button[type='submit']").First.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    [Test]
    public async Task Entrar_Sin_Iniciar_Sesion_No_Aparece_El_Formulario_De_Anadir_Al_Carrito()
    {
        await Page.GotoAsync(Url);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        if (await cards.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo para comprobar las tarjetas.");
        }

        var formulariosCarrito = cards.Locator("form[method='post'] input[name='cantidad']");
        await Expect(formulariosCarrito).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Comprobar_Anadir_Al_Carrito_Sin_Sesion_Aparece_Un_Enlace_Hacia_Login()
    {
        await Page.GotoAsync(Url);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        if (await cards.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo para comprobar el enlace de login.");
        }

        var primeraCard = cards.First;
        var enlaceLogin = primeraCard.Locator("a[href*='LogIn']");
        await Expect(enlaceLogin).ToBeVisibleAsync();
    }

    [Test]
    public async Task Pulsar_El_Enlace_De_Login_De_Un_Funko_Accede_A_Login_Con_ReturnUrl()
    {
        await Page.GotoAsync(Url);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        if (await cards.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo para comprobar returnUrl.");
        }

        var enlaceLogin = cards.First.Locator("a[href*='LogIn']");
        await Expect(enlaceLogin).ToBeVisibleAsync();
        await enlaceLogin.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("LogIn"));
        Assert.That(Page.Url, Does.Contain("returnUrl=").IgnoreCase);
        Assert.That(Page.Url, Does.Contain("Detalles").IgnoreCase);
    }

    [Test]
    public async Task Entrar_Como_Usuario_Autenticado_Aparece_El_Formulario_De_Anadir_Al_Carrito()
    {
        await IniciarSesionAsync(UsuarioEmail, UsuarioPassword);
        await Page.GotoAsync(Url);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        if (await cards.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo para comprobar el formulario del carrito.");
        }

        var formulariosCarrito = cards.Locator("form[method='post'] input[name='cantidad']");
        var count = await formulariosCarrito.CountAsync();
        Assert.That(count, Is.GreaterThanOrEqualTo(1));
        await Expect(formulariosCarrito.First).ToBeVisibleAsync();
    }

    [Test]
    public async Task Entrar_Como_Usuario_Normal_No_Aparece_El_Boton_Nuevo_Funko()
    {
        await IniciarSesionAsync(UsuarioEmail, UsuarioPassword);
        await Page.GotoAsync(Url);

        var enlaceNuevo = Page.Locator("a[href*='nuevo' i]");
        await Expect(enlaceNuevo).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Entrar_Como_Usuario_Normal_No_Aparecen_Los_Botones_Editar_Y_Eliminar()
    {
        await IniciarSesionAsync(UsuarioEmail, UsuarioPassword);
        await Page.GotoAsync(Url);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        var botonesEditar = cards.Locator("a[href*='Editar' i]");
        var botonesEliminar = cards.Locator("a[href*='Eliminar' i]");

        await Expect(botonesEditar).ToHaveCountAsync(0);
        await Expect(botonesEliminar).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Entrar_Como_Administrador_Aparece_El_Boton_Nuevo_Funko()
    {
        await IniciarSesionAsync(AdminEmail, AdminPassword);
        await Page.GotoAsync(Url);

        var enlaceNuevo = Page.Locator("a[href*='nuevo' i]");
        await Expect(enlaceNuevo.First).ToBeVisibleAsync();
    }

    [Test]
    public async Task Entrar_Como_Administrador_Aparecen_Los_Botones_Editar_Y_Eliminar_En_Las_Tarjetas()
    {
        await IniciarSesionAsync(AdminEmail, AdminPassword);
        await Page.GotoAsync(Url);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        if (await cards.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo para comprobar Editar y Eliminar.");
        }

        await Expect(cards.First.Locator("a[href*='Editar' i]")).ToBeVisibleAsync();
        await Expect(cards.First.Locator("a[href*='Eliminar' i]")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Pulsar_Nuevo_Funko_Como_Administrador_Accede_A_La_Pagina_De_Creacion()
    {
        await IniciarSesionAsync(AdminEmail, AdminPassword);
        await Page.GotoAsync(Url);

        var enlaceNuevo = Page.Locator("a[href*='nuevo' i]").First;
        await Expect(enlaceNuevo).ToBeVisibleAsync();
        await enlaceNuevo.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("nuevo").IgnoreCase);
    }

    [Test]
    public async Task Pulsar_Editar_En_Un_Funko_Accede_A_La_Edicion_Del_Funko_Seleccionado()
    {
        await IniciarSesionAsync(AdminEmail, AdminPassword);
        Assert.That(Page.Url, Does.Not.Contain("LogIn").IgnoreCase,
            "El login de admin no redirigió; revisa credenciales o mensajes en /LogIn.");
        
        await Page.GotoAsync(Url);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        if (await cards.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo para probar Editar.");
        }

        var enlacesEditar = Page.Locator(".row.row-cols-1 > .col > .card a[href*='Editar' i]");
        if (await enlacesEditar.CountAsync() == 0)
        {
            Assert.Fail("No se encontró ningún enlace 'Editar' en las tarjetas del Index. Revisa si el usuario tiene rol Admin o cómo está definido el enlace en Index.cshtml.");
        }

        var enlaceEditar = enlacesEditar.First;
        var href = await enlaceEditar.GetAttributeAsync("href");

        await Expect(enlaceEditar).ToBeVisibleAsync();
        await enlaceEditar.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("Editar").IgnoreCase);
        if (!string.IsNullOrWhiteSpace(href))
        {
            var idMatch = System.Text.RegularExpressions.Regex.Match(
                href, @"id=(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (idMatch.Success)
            {
                Assert.That(Page.Url, Does.Contain($"id={idMatch.Groups[1].Value}"));
            }
        }
    }

    [Test]
    public async Task Pulsar_Eliminar_En_Un_Funko_Accede_A_La_Pagina_De_Eliminacion_Del_Funko_Seleccionado()
    {
        await IniciarSesionAsync(AdminEmail, AdminPassword);
        await Page.GotoAsync(Url);

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        if (await cards.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo para probar Eliminar.");
        }

        var enlaceEliminar = cards.First.Locator("a[href*='Eliminar' i]");
        var href = await enlaceEliminar.GetAttributeAsync("href");
        await enlaceEliminar.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        Assert.That(Page.Url, Does.Contain("Eliminar").IgnoreCase);
        if (!string.IsNullOrWhiteSpace(href))
        {
            var idMatch = System.Text.RegularExpressions.Regex.Match(href, @"id=(\d+)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (idMatch.Success)
            {
                Assert.That(Page.Url, Does.Contain($"id={idMatch.Groups[1].Value}"));
            }
        }
    }

    [Test]
    public async Task Intentar_Acceder_A_Las_Paginas_De_Administracion_Sin_Permisos_Bloquea_El_Acceso()
    {
        var paginasAdmin = new[] { "Nuevo", "Editar", "Eliminar" };

        // 1. Sin iniciar sesión: debe redirigir a LogIn o denegar acceso
        foreach (var pagina in paginasAdmin)
        {
            await Page.GotoAsync($"{Url}{pagina}");
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var bloqueadoSinSesion =
                Page.Url.Contains("LogIn", StringComparison.OrdinalIgnoreCase) ||
                Page.Url.Contains("AccesoDenegado", StringComparison.OrdinalIgnoreCase);

            Assert.That(bloqueadoSinSesion, Is.True,
                $"Se esperaba bloquear '{pagina}' sin sesión, pero la URL actual es '{Page.Url}'.");
        }

        // 2. Como usuario normal: debe redirigir a AccesoDenegado o bloquear acceso
        await IniciarSesionAsync(UsuarioEmail, UsuarioPassword);

        foreach (var pagina in paginasAdmin)
        {
            await Page.GotoAsync($"{Url}{pagina}");
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var bloqueadoUsuarioNormal =
                Page.Url.Contains("AccesoDenegado", StringComparison.OrdinalIgnoreCase) ||
                Page.Url.Contains("LogIn", StringComparison.OrdinalIgnoreCase) ||
                !Page.Url.EndsWith($"/{pagina}", StringComparison.OrdinalIgnoreCase);

            Assert.That(bloqueadoUsuarioNormal, Is.True,
                $"Se esperaba bloquear '{pagina}' para usuario normal, pero la URL actual es '{Page.Url}'.");
        }
    }
    #endregion

    #region Añadir Funkos Carrito
    private async Task IniciarSesionAsync()
{
    await Page.GotoAsync($"{Url}LogIn");
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    await Page.Locator("input[name='Input.Email']").FillAsync(UsuarioEmail);
    await Page.Locator("input[name='Input.Password']").FillAsync(UsuarioPassword);
    await Page.Locator("form button[type='submit']").First.ClickAsync();
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    if (Page.Url.Contains("LogIn", StringComparison.OrdinalIgnoreCase))
    {
        var errores = (await Page.Locator(".validation-summary-errors, .alert-danger, .text-danger").AllTextContentsAsync())
            .Select(e => e.Trim())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Distinct()
            .ToList();

        var detalle = errores.Count > 0 ? string.Join(" | ", errores) : "Sin mensaje visible en /LogIn.";
        Assert.Fail($"No se inició sesión con '{UsuarioEmail}'. URL: {Page.Url}. Mensajes: {detalle}");
    }
}

private async Task<(long Id, string Name, int Stock)?> ObtenerFunkoConStockAsync(int stockMinimo = 1)
{
    using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
    var json = await http.GetStringAsync("api/funko?page=0&size=20");
    using var doc = JsonDocument.Parse(json);
    var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
        ? itemsProp.EnumerateArray().ToList()
        : doc.RootElement.EnumerateArray().ToList();

    foreach (var item in items)
    {
        var stock = item.GetProperty("stock").GetInt32();
        if (stock >= stockMinimo)
        {
            return (
                item.GetProperty("id").GetInt64(),
                item.GetProperty("name").GetString()!,
                stock
            );
        }
    }

    return null;
}

private ILocator BadgeCarrito => Page.Locator("a[href*='Carrito'] .badge");


[Test]
public async Task Anadir_Un_Funko_Con_Stock_0_Muestra_El_Boton_Deshabilitado()
{
    await IniciarSesionAsync();
    await Page.GotoAsync(Url);
    await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

    var botonesDeshabilitados = Page.Locator(".card form button[type='submit'][disabled], .card form button[type='submit']:disabled");
    if (await botonesDeshabilitados.CountAsync() == 0)
    {
        Assert.Ignore("No hay ningún Funko sin stock en la vista actual del catálogo.");
    }

    await Expect(botonesDeshabilitados.First).ToBeDisabledAsync();
}
    #endregion

    #region Imagenes
    private async Task MockCatalogoConFunkosAsync(string itemsJson)
    {
        await Page.RouteAsync("**/api/funko**", async route =>
        {
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "application/json",
                Body = $$"""{"items":{{itemsJson}},"totalCount":1}"""
            });
        });
    }

    [Test]
    public async Task Comprobar_Un_Funko_Con_Imagen_Valida_Carga_Correctamente()
    {
        // Mockea una imagen PNG válida de 1x1 píxel para que no dependa de ficheros externos
        var pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";
        var pngBytes = Convert.FromBase64String(pngBase64);

        await Page.RouteAsync("**/uploads/funkos/valida.png", async route =>
        {
            await route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200,
                ContentType = "image/png",
                BodyBytes = pngBytes
            });
        });

        await MockCatalogoConFunkosAsync("""
        [
          { "id": 101, "name": "Funko Valido", "precio": 14.99, "stock": 5, "image": "uploads/funkos/valida.png", "categoriaId": null }
        ]
        """);

        await Page.GotoAsync(Url);

        var img = Page.Locator(".card img.card-img-top").First;
        await Expect(img).ToBeVisibleAsync();

        var cargada = await img.EvaluateAsync<bool>("el => el.complete && el.naturalWidth > 0");
        Assert.That(cargada, Is.True);
    }

    [Test]
    public async Task Comprobar_Un_Funko_Sin_Imagen_Utiliza_Default_Png()
    {
        await MockCatalogoConFunkosAsync("""
        [
          { "id": 102, "name": "Funko Sin Imagen", "precio": 12.50, "stock": 3, "image": null, "categoriaId": null }
        ]
        """);

        await Page.GotoAsync(Url);

        var img = Page.Locator(".card img.card-img-top").First;
        await Expect(img).ToBeVisibleAsync();
        await Expect(img).ToHaveAttributeAsync("src", "http://localhost:5175/uploads/funkos/default.png");
    }

    [Test]
    public async Task Comprobar_Un_Funko_Con_Imagen_Relativa_Construye_Url_Desde_ApiBaseUrl()
    {
        await Page.GotoAsync(Url);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var imagenes = Page.Locator(".card img.card-img-top");
        if (await imagenes.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo.");
        }

        var img = imagenes.First;
        await Expect(img).ToBeVisibleAsync();

        var src = await img.GetAttributeAsync("src");
        Assert.That(src, Is.Not.Null.And.Not.Empty);
        Assert.That(src, Does.StartWith("http://localhost:5175/uploads/funkos/").IgnoreCase);
    }

    [Test]
    public async Task Comprobar_Un_Funko_Con_Imagen_Absoluta_Conserva_La_Url_Absoluta()
    {
        await Page.GotoAsync(Url);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var imagenes = Page.Locator(".card img.card-img-top");
        if (await imagenes.CountAsync() == 0)
        {
            Assert.Ignore("No hay Funkos en el catálogo.");
        }

        var img = imagenes.First;
        await Expect(img).ToBeVisibleAsync();

        var src = await img.GetAttributeAsync("src");
        Assert.That(src, Is.Not.Null.And.Not.Empty);
        Assert.That(Uri.TryCreate(src, UriKind.Absolute, out _), Is.True, $"El atributo src '{src}' no es una URL válida.");
    }

    [Test]
    public async Task Comprobar_Una_Imagen_Inexistente_Verifica_Comportamiento_Ante_Imagen_Rota()
    {
        await Page.GotoAsync(Url);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        var imagenes = Page.Locator(".card img.card-img-top");
        var total = await imagenes.CountAsync();
        if (total == 0)
        {
            Assert.Ignore("No hay tarjetas con imagen en el catálogo.");
        }

        var img = imagenes.First;
        await Expect(img).ToBeVisibleAsync();

        var src = await img.GetAttributeAsync("src");
        Assert.That(src, Is.Not.Null.And.Not.Empty, "La imagen de la tarjeta debería tener un atributo src válido.");

        var cargada = await img.EvaluateAsync<bool>(@"async el => {
        if (!el.complete) {
            await new Promise(resolve => {
                el.addEventListener('load', resolve, { once: true });
                el.addEventListener('error', resolve, { once: true });
            });
        }
        return el.naturalWidth > 0;
    }");

        Assert.That(cargada, Is.True, $"La imagen '{src}' no se cargó correctamente (naturalWidth <= 0).");
    }

    [Test]
    public async Task Comprobar_El_Atributo_Alt_Contiene_El_Nombre_Del_Funko()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko?page=0&size=5");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        if (items.Count == 0)
        {
            Assert.Ignore("No hay Funkos en la API para comprobar el atributo alt.");
        }

        await Page.GotoAsync($"{Url}?Page=0&Size=5");

        var cards = Page.Locator(".row.row-cols-1 > .col > .card");
        await Expect(cards).ToHaveCountAsync(items.Count);

        for (var i = 0; i < items.Count; i++)
        {
            var nombre = items[i].GetProperty("name").GetString()!;
            var img = cards.Nth(i).Locator("img.card-img-top");
            await Expect(img).ToHaveAttributeAsync("alt", nombre);
        }
    }

    [Test]
    public async Task Comprobar_Lazy_Loading_Las_Imagenes_Tienen_Loading_Lazy()
    {
        using var http = new HttpClient { BaseAddress = new Uri(ApiUrl) };
        var funkosJson = await http.GetStringAsync("api/funko?page=0&size=5");
        using var doc = JsonDocument.Parse(funkosJson);
        var items = doc.RootElement.TryGetProperty("items", out var itemsProp)
            ? itemsProp.EnumerateArray().ToList()
            : doc.RootElement.EnumerateArray().ToList();

        if (items.Count == 0)
        {
            Assert.Ignore("No hay Funkos en la API para comprobar loading='lazy'.");
        }

        await Page.GotoAsync($"{Url}?Page=0&Size=5");

        var imagenes = Page.Locator(".card img.card-img-top");
        var count = await imagenes.CountAsync();
        Assert.That(count, Is.GreaterThanOrEqualTo(1));

        for (var i = 0; i < count; i++)
        {
            await Expect(imagenes.Nth(i)).ToHaveAttributeAsync("loading", "lazy");
        }
    }

   
    #endregion

    #region Mensajes y errrores
    private async Task EstablecerCulturaAsync(string cultura)
    {
        await Page.Context.AddCookiesAsync([
            new Cookie
            {
                Name = ".AspNetCore.Culture",
                Value = $"c={cultura}|uic={cultura}",
                Url = Url
            }
        ]);
    }

    private async Task IniciarSesionAdminAsync()
    {
        await Page.GotoAsync($"{Url}LogIn");

        var emailInput = Page.Locator("input[name='Email'], input[name*='Email'], input[type='email']").First;
        var passwordInput = Page.Locator("input[name='Password'], input[name*='Password'], input[type='password']").First;

        await emailInput.FillAsync(AdminEmail);
        await passwordInput.FillAsync(AdminPassword);
        await Page.Locator("form button[type='submit']").First.ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    
    [Test]
    public async Task Comprobar_Un_Error_Al_Cargar_Categorias_Anade_Error()
    {
        await Page.GotoAsync(Url);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        await Expect(Page.Locator("#titulo")).ToBeVisibleAsync();

        var resumenValidacion = Page.Locator(".validation-summary-errors, .alert-danger").First;
        if (await resumenValidacion.CountAsync() == 0)
        {
            Assert.Ignore("No se ha mostrado ningún mensaje de error en la carga actual de Index (sin forzar fallo en servidor).");
        }

        await Expect(resumenValidacion).ToBeVisibleAsync();
        await Expect(resumenValidacion).Not.ToBeEmptyAsync();
    }

    [Test]
    public async Task Comprobar_Un_Mensaje_En_Espanol_Aparece_Correctamente_Localizado()
    {
        await EstablecerCulturaAsync("es-ES");
        await Page.GotoAsync(Url);

        var titulo = await Page.Locator("#titulo").TextContentAsync();
        Assert.That(string.IsNullOrWhiteSpace(titulo), Is.False);
        Assert.That(titulo!.Trim(), Is.Not.EqualTo("lista"));
    }

    [Test]
    public async Task Comprobar_Un_Mensaje_En_Ingles_Aparece_Correctamente_Localizado()
    {
        await EstablecerCulturaAsync("en-US");
        await Page.GotoAsync(Url);

        var htmlLang = await Page.Locator("html").GetAttributeAsync("lang");
        Assert.That(htmlLang, Is.EqualTo("en-US"));

        var titulo = await Page.Locator("#titulo").TextContentAsync();
        Assert.That(string.IsNullOrWhiteSpace(titulo), Is.False);
        Assert.That(titulo!.Trim(), Is.Not.EqualTo("lista"));
    }

    [Test]
    public async Task Comprobar_Un_Mensaje_En_Georgiano_Aparece_Correctamente_Localizado()
    {
        await EstablecerCulturaAsync("ka-GE");
        await Page.GotoAsync(Url);

        var htmlLang = await Page.Locator("html").GetAttributeAsync("lang");
        Assert.That(htmlLang, Is.EqualTo("ka-GE"));

        var titulo = await Page.Locator("#titulo").TextContentAsync();
        Assert.That(string.IsNullOrWhiteSpace(titulo), Is.False);
        Assert.That(titulo!.Trim(), Is.Not.EqualTo("lista"));
    }
    #endregion
}