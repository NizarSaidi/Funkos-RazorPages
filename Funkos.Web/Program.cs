using Funkos.Service;
using Funkos.Service.Categoria;
using System.Globalization;
using Funkos.Infrastructure;
using Funkos.Infrastructure.Data;
using Funkos.Infrastructure.Data.DbContext;
using Funkos.Models;
using Funkos.Web.Auth;
using Funkos.Web.Location;
using Funkos.Web.Location.culturas;
using Funkos.Web.Service;
using Funkos.Web.Service.Carrito;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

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

builder.Services.AddLocalization(options => options.ResourcesPath = "Location/culturas");
builder.Services.AddRazorPages().AddViewLocalization().AddDataAnnotationsLocalization();

// Add services to the container.
// Autorización en el servidor por convenciones (además de los [Authorize] de cada PageModel):
// - Las páginas que modifican Funkos -> solo Admin
// - /MiZona -> cualquier usuario autenticado (edita sus propios datos)
// - El resto (Index, LogIn, Registrarse, AccesoDenegado, Error) es público
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizePage("/Nuevo", Politicas.SoloAdmin);
    options.Conventions.AuthorizePage("/Editar", Politicas.SoloAdmin);
    options.Conventions.AuthorizePage("/Eliminar", Politicas.SoloAdmin);
    options.Conventions.AuthorizePage("/MiZona");
    options.Conventions.AuthorizePage("/Carrito");
}).AddDataAnnotationsLocalization(options =>
{
    options.DataAnnotationLocalizerProvider = (type, factory) =>
        factory.Create(typeof(SharedResource));
});;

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

builder.Services.AddScoped<ICarritoService, CarritoService>();
// PostgreSQL: el mismo AppDbContext (y la misma BD) que la API.
// La cadena de conexión se lee de User Secrets (compartidos con la API) o de variables de entorno.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? builder.Configuration.GetConnectionString("Postgres")
                       ?? throw new InvalidOperationException(
                           "Falta ConnectionStrings:DefaultConnection (User Secrets o variable de entorno ConnectionStrings__DefaultConnection)");

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));


// ============================================================================
// USUARIOS: AUTENTICACIÓN (cookies) Y AUTORIZACIÓN (roles)
// ============================================================================
// Repositorio + servicio de usuarios + PasswordHasher (contraseñas con hash PBKDF2)
builder.Services.AddUsuarioServices();

// Comprueba la cookie contra la BD en cada petición (usuario borrado / rol cambiado)
builder.Services.AddScoped<UsuarioCookieEvents>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/LogIn"; // sin sesión -> al login (con ?ReturnUrl=...)
    options.LogoutPath = "/LogOut";
    options.AccessDeniedPath = "/AccesoDenegado"; // con sesión pero sin el rol necesario
    options.Cookie.Name = "Funkos.Auth";
    options.Cookie.HttpOnly = true; // JavaScript no puede leer la cookie
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest // en local se puede usar el perfil http
    : CookieSecurePolicy.Always; // en producción, solo por HTTPS
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.EventsType = typeof(UsuarioCookieEvents);
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Politicas.SoloAdmin, policy => policy
    .RequireAuthenticatedUser()
    .RequireRole(nameof(RolUsuario.Admin)));
});

var app = builder.Build();

// Administrador inicial (credenciales desde configuración: AdminSeed:Email / AdminSeed:Password).
// Solo lo crea si todavía no hay ningún Admin, así que no genera duplicados.
await AdminSeeder.SeedAsync(app.Services, app.Configuration);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
app.UseExceptionHandler("/Error");
// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
app.UseHsts();
}
app.UseAppLocalization(); //Antes para que se confugure el idioma

app.UseRouting();

app.UseAuthentication(); // Primero: ¿quién eres? (lee la cookie)
app.UseAuthorization(); // Segundo: ¿qué puedes hacer? (roles / políticas)
app.UseSession();

app.MapStaticAssets();
app.MapRazorPages()
.WithStaticAssets();

app.Run();