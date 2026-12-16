using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace Funkos.Web.Location;

public static class LocalizationConfig
{
    public static IServiceCollection AddAppLocalization(this IServiceCollection services)
    {
        services.AddLocalization();
        return services;
    }

    public static IApplicationBuilder UseAppLocalization(this IApplicationBuilder app)
    {
        var culturas = new[]
        {
            new CultureInfo("es"),
            new CultureInfo("en"),
            new CultureInfo("ka")
        };

        var opciones = new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture("es"),
            SupportedCultures = culturas,
            SupportedUICultures = culturas,
            ApplyCurrentCultureToResponseHeaders = true
        };

        // La query viaja como ?lang=en-US
        var proveedorQuery = new QueryStringRequestCultureProvider
        {
            QueryStringKey = "lang",
            UIQueryStringKey = "lang"
        };

        opciones.RequestCultureProviders = new List<IRequestCultureProvider>
        {
            proveedorQuery,
            new CookieRequestCultureProvider(),
            new AcceptLanguageHeaderRequestCultureProvider()
        };

        app.UseRequestLocalization(opciones);
        return app;
    }
}