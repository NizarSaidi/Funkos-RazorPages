using Funkos.Service;
using Funkos.Service.Categoria;
using System.Globalization;
using Funkos.Web.Service;

// Cultura de la web: español (moneda €, fechas...) pero con PUNTO decimal.
// Motivo: los <input type="number"> del navegador siempre envían "12.99", y el model binding
// lee los números con la cultura actual. Con es-ES normal, "12.99" se convertía en 1299.
var cultura = (CultureInfo)CultureInfo.GetCultureInfo("es-ES").Clone();
cultura.NumberFormat.NumberDecimalSeparator = ".";
cultura.NumberFormat.NumberGroupSeparator = "";
cultura.NumberFormat.CurrencyDecimalSeparator = ".";
cultura.NumberFormat.CurrencyGroupSeparator = "";
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5175/") });

var baseUrl = builder.Configuration["ApiBaseUrl"] 
              ?? throw new InvalidOperationException("Falta ApiBaseUrl en appsettings.json");

builder.Services.AddHttpClient<IFunkoService, FunkoApiService>(client =>
{
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddHttpClient<ICategoriaService, CategoriaHttpClientService>(client =>
{
    client.BaseAddress = new Uri(baseUrl);
});

// Proveedores: solo se usa para el desplegable de Nuevo y Editar
builder.Services.AddHttpClient<ProveedorApiService>(client =>
{
    client.BaseAddress = new Uri(baseUrl);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseRouting();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();