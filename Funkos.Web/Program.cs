using Funkos.Service;
using Funkos.Service.Categoria;
using Funkos.Web.Service;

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