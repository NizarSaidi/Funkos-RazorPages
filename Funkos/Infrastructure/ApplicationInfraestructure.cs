using System.Reflection;
using System.Text;
using System.Threading.RateLimiting;
using Asp.Versioning;
using FluentValidation;
using Funkos.Cache;
using Funkos.DbContext;
using Funkos.GraphQL.Mutations;
using Funkos.GraphQL.Queries;
using Funkos.GraphQL.Subscriptions;
using Funkos.GraphQL.Types;
using Funkos.Infrastructure.Storage;
using Funkos.Middleware;
using Funkos.Models;
using Funkos.Mongo;
using Funkos.RealTime.Notificaciones;
using Funkos.Repositories;
using Funkos.Repositories.Categoria;
using Funkos.Repositories.Proveedor;
using Funkos.Service;
using Funkos.Service.Categoria;
using Funkos.Service.Decorator;
using Funkos.Service.Proveedor;
using Funkos.Service.Storage;
using Funkos.Validations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MongoDB.Driver;
using StackExchange.Redis;
using Swashbuckle.AspNetCore.Filters;
using RateLimitPartition = System.Threading.RateLimiting.RateLimitPartition;
using IOPath = System.IO.Path;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Funkos.EjemplosSwagger.AuthSwagger;
using Funkos.EjemplosSwagger.CategoriaSwagger;
using Funkos.EjemplosSwagger.FunkosSwagger;
using Funkos.EjemplosSwagger.ProveedorSwagger;
using Funkos.Infrastructure.Data.DbContext;

namespace Funkos.Infrastructure;

public static class ApplicationInfraestructure
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var isDevelopment = configuration.GetValue<string>("ASPNETCORE_ENVIRONMENT") == "Development";

        #region Repositorios y Servicios CRUD
        services.AddScoped<IFunkoRepository, FunkoRepository>();
        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<IProveedorRepository, ProveedorRepository>();
        
        services.AddScoped<FunkoService>();
        services.AddScoped<ProveedorService>();
        services.AddScoped<CategoriaService>();
        #endregion

        #region VALIDACIONES (FluentValidation)
        // Registrar los validators --> NO ejecuta la validación por sí solo
        services.AddValidatorsFromAssemblyContaining<ProveedorUpdateValidation>();
        // Ejecución automática vía action filter --> Paquete FluentValidation .AspNetCore
        // Requiere llamarse DESPUÉS de AddControllers() = Solo funciona en MVC/controllers
        //builder.Services.AddFluentValidationAutoValidation();
        #endregion

        #region Decorator
        // Decorator como servicio que recibirá el Controller
        services.AddScoped<IFunkoService>(sp => new CachedFunkoServiceDecorator(sp.GetRequiredService<FunkoService>(), sp.GetRequiredService<ICacheService>(), sp.GetRequiredService<ILogger<CachedFunkoServiceDecorator>>()));
        services.AddScoped<ICategoriaService>(sp => new CachedCategoriaServiceDecorator(sp.GetRequiredService<CategoriaService>(), sp.GetRequiredService<ICacheService>(), sp.GetRequiredService<ILogger<CachedCategoriaServiceDecorator>>()));
        services.AddScoped<IProveedorService>(sp => new CachedProveedorServiceDecorator(sp.GetRequiredService<ProveedorService>(), sp.GetRequiredService<ICacheService>(), sp.GetRequiredService<ILogger<CachedProveedorServiceDecorator>>()));
        #endregion

        #region POSTGRESQL
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        // Conectamos desde appsettings
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        #endregion

        #region MONGO
        // MongoClient es thread-safe ==> se Reutiliza durante toda la app. MongoDbContext solo tiene referencias a la BD y a las colecciones.
        // No tiene el comportamiento de seguimiento de entidades de un DbContext de EF Core.
        var settings = configuration.GetSection("MongoDbSettings").Get<MongoDbSettings>()!;
        // Registrar configuración
        services.AddSingleton(settings);
        // Crear una única instancia de MongoClient
        services.AddSingleton<IMongoClient>(_ => new MongoClient(settings.ConnectionString));
        // Registrar contexto
        services.AddSingleton<MongoDbContext>();
        
        #endregion

        #region REDIS - CACHE
        //IConnectionMultiplexer ==> Objeto principal de StackExchange.Redis que gestiona las conexiones con el servidor Redis.
        // Desde él se puede obtener una BD Redis
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(
            configuration["Redis:ConnectionString"]!));

        services.AddSingleton<ICacheService, RedisCacheService>();
        services.Configure<CacheOptions>(configuration.GetSection(CacheOptions.SectionName));
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration["Redis:ConnectionString"];
        });

        #endregion

        #region IMAGES
        services.AddScoped<IStorageService, FileSystemStorageService>();
        services.Configure<StorageSettings>(configuration.GetSection("Storage"));

        // Configurar límite de formularios multipart
        services.Configure<FormOptions>(options =>
        {
            options.MultipartBodyLengthLimit = 10 * 1024 * 1024; // 10 MB
        });
        #endregion
        
        #region SignalR y JWT
        // Registrar SignalR + Mapearlo con autorizacion + Cache.
        services.AddSignalR().AddHubOptions<NotificacionesHub>(options =>
        {
            options.EnableDetailedErrors = true;  // Solo en desarrollo
        })
            // Junto a Redis --> Redis Backplane
        .AddStackExchangeRedis("localhost:6379", options =>
        {
            options.Configuration.ChannelPrefix = "FunkosApp";
        });
        
        #endregion

        #region CORS
        services.AddCors(options =>
        {
            options.AddPolicy("ClientesDev", policy =>
                policy.WithOrigins(
                        "http://localhost:5175", 
                        "https://localhost:5175", 
                        "http://localhost:63342"
                    )
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());  // ¡Imprescindible para SignalR!
            
            // Política restrictiva para producción (Dominio real de la app)
            options.AddPolicy("ClientesProd", policy =>
                policy.WithOrigins("https://funkosapi.com")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
        });
        #endregion

        #region RateLimit
        // Añade los servicios de limitación de tasa (Rate Limiting) al contenedor de dependencias de la aplicación
        services.AddRateLimiter(options =>{

            // Define una política de control de tráfico llamada "api" (pensada para usuarios generales/IPs)
            options.AddPolicy("api", context =>
            {
                // Obtiene la dirección IP del cliente que hace la petición; si no se puede determinar, usa "unknown"
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                
                // Crea una partición de límite de tasa basada en la IP utilizando una ventana fija (Fixed Window)
                return RateLimitPartition.GetFixedWindowLimiter(
                    ip, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,                                    // Máximo de 100 peticiones permitidas por ventana de tiempo
                        Window = TimeSpan.FromMinutes(1),                     // Duración de la ventana de tiempo (1 minuto)
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst // Si hay cola, las peticiones más antiguas se procesan primero
                    });
            });

            // Define otra política llamada "premium" (enfocada a usuarios autenticados/identificados por su token)
            options.AddPolicy("premium", context =>
            {
                // Busca el claim "sub" (ID de usuario) en el token JWT; si no está logueado, se le trata como "anonymous"
                var userId = context.User.FindFirst("sub")?.Value ?? "anonymous";
                
                // Crea una partición de límite de tasa usando el ID del usuario con una ventana fija más permisiva
                return RateLimitPartition.GetFixedWindowLimiter(
                    userId, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 1000,                  // Máximo de 1000 peticiones permitidas por ventana
                        Window = TimeSpan.FromMinutes(1)     // Duración de la ventana de tiempo (1 minuto)
                    });
            });

            // Configura qué ocurre globalmente cuando un usuario supera el límite permitido (Exceso de peticiones)
            options.OnRejected = async (context, cancellationToken) =>
            {
                // Cambia el código de estado HTTP de la respuesta a 429 Too Many Requests (Demasiadas solicitudes)
                context.HttpContext.Response.StatusCode = 429;
                
                // Escribe una respuesta personalizada en formato JSON informando del error al cliente
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    error = "Demasiadas peticiones. Intenta de nuevo más tarde.",
                    
                    // Intenta extraer del sistema cuánto tiempo exacto debe esperar el cliente para reintentar
                    retryAfter = context.Lease.TryGetMetadata(
                        MetadataName.RetryAfter, out var retryAfter)
                        ? retryAfter.TotalSeconds   // Si existe el dato, devuelve los segundos de espera
                        : (double?)null             // Si no, devuelve nulo
                }, cancellationToken);
            };
        });
        
        // Para el Middleware
        services.AddSingleton<RateLimitingState>(); // particiones (IP + verbo + ruta)
        #endregion

        #region GRAPHQL con HotChocolate
        var graphqlServer = services
            .AddGraphQLServer()
            .AddQueryType<TiendaQuery>()
            .AddMutationType<TiendaMutation>()
            .AddType<FunkoType>()
            .AddType<CategoriaType>()
            .AddType<ProveedorType>()
            .AddSubscriptionType<Subscription>()
            .AddType<UploadType>()
            .AddInMemorySubscriptions()
            .AddAuthorization()
            .AddFiltering()
            .AddSorting()
            // Un solo contrato: los types se construyen sobre losDTOs y
            // RemoveUnreachableTypes elimina del esquema cualquier tipo registrado al que ninguna operación pueda llegar.
            // Así la introspección nunca vuelve a prometer campos que no se pueden consultar.
            .ModifyOptions(options => options.RemoveUnreachableTypes = true)
            .AddProjections();
        
        // Control de errores e Introspección de GraphQL según configuración o entorno
            graphqlServer.ModifyRequestOptions(opt =>
            {
                opt.IncludeExceptionDetails = isDevelopment;
            });
     
            if (!isDevelopment)
            {
                graphqlServer.DisableIntrospection();
            }
        

        #endregion
        
        #region EMAIL
        /*
         *
         */
        #endregion

        #region SWAGGER
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Version = "v1.0.0",
                Title = "Funkos API",
                Description = "API REST para gestion de Funkos",
                Contact = new OpenApiContact
                {
                    Name = "Marcos Jodar Gómez",
                    Email = "marcoselmejordelmundo@gmail.com"
                }
            });

            // Incluir comentarios XML (solo si existe: si no, IncludeXmlComments lanza FileNotFoundException)
            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = IOPath.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }

            options.EnableAnnotations();
            options.ExampleFilters();
            
        });
        services.AddSwaggerExamplesFromAssemblyOf<SignupRequestExample>();
        services.AddSwaggerExamplesFromAssemblyOf<LoginRequestExample>();
        services.AddSwaggerExamplesFromAssemblyOf<CreateCategoriaExample>();
        services.AddSwaggerExamplesFromAssemblyOf<UpdateCategoriaExample>();
        services.AddSwaggerExamplesFromAssemblyOf<CreateProveedorExample>();
        services.AddSwaggerExamplesFromAssemblyOf<UpdateProveedorExample>();
        services.AddSwaggerExamplesFromAssemblyOf<CreateFunkoExample>();
        services.AddSwaggerExamplesFromAssemblyOf<UpdateFunkoExample>();
        
        #endregion

        #region VERSIONADO
        /*
         * services.AddApiVersioning(options =>
        {
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.ReportApiVersions = true;
        })

        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Funkos API", Version = "v1" });
            options.SwaggerDoc("v2", new OpenApiInfo { Title = "Funkos API", Version = "v2" });
            
        });
         */
       

        #endregion

        
        
        return services;
    }
}