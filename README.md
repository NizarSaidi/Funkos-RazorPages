# Funkos Razor Pages

Tienda de Funkos con dos aplicaciones ASP.NET Core (.NET 10):

- **API REST (`Funkos`)**: gestiona Funkos, categorías y proveedores. Guarda los datos en PostgreSQL y MongoDB, usa Redis como caché y además ofrece GraphQL y notificaciones en tiempo real con SignalR.
- **Web (`Funkos.Web`)**: interfaz hecha con **Razor Pages** que consume la API por HTTP para listar, buscar, ver, crear, editar y eliminar Funkos. Además tiene **usuarios con login y roles** (Admin / User) y un **carrito de la compra** guardado en sesión.

> Proyecto del módulo *Desarrollo Web en Entorno Servidor* (2.º DAW).

---

## Índice

1. [Arquitectura](#arquitectura)
2. [Tecnologías](#tecnologías)
3. [Requisitos](#requisitos)
4. [Puesta en marcha](#puesta-en-marcha)
5. [La web (Razor Pages)](#la-web-razor-pages)
6. [Usuarios, login y roles](#usuarios-login-y-roles)
7. [Carrito de la compra](#carrito-de-la-compra)
8. [La API](#la-api)
9. [Datos semilla](#datos-semilla)
10. [Configuración](#configuración)
11. [Tests](#tests)
12. [Notas y problemas conocidos](#notas-y-problemas-conocidos)

---

## Arquitectura

```
┌──────────────────────┐   HTTP (HttpClient)   ┌────────────────────────────────────────┐
│  Funkos.Web          │ ────────────────────► │  Funkos (API REST)                     │
│  Razor Pages         │                       │  Controller → Service → Repository     │
│  localhost:5245      │ ◄──── imágenes ────── │  localhost:5175                        │
│                      │                       └──────┬───────────────┬──────────┬──────┘
│  · Cookies (login)   │                              │               │          │
│  · Sesión (carrito)  │                       PostgreSQL         MongoDB      Redis
└─────────┬────────────┘                   (Funkos, Categorías,  (Proveedores)  (caché)
          │      EF Core (solo usuarios)       Usuarios)
          └───────────────────────────────────────►┘
```

- **Funkos, categorías y proveedores:** la web no toca esas tablas. En cada página, los `OnGet`/`OnPost` del `PageModel` llaman a un servicio HTTP (`FunkoApiService`, `CategoriaHttpClientService`, `ProveedorApiService`), y ese servicio hace la petición a la API.
- **Usuarios:** la web usa directamente el mismo `AppDbContext` y la misma base de datos PostgreSQL que la API (tabla `Usuarios`), a través de `IUsuarioService` del proyecto `Funkos`.
- **Carrito:** vive en la sesión del servidor (memoria), no en la base de datos.

### Proyectos de la solución

| Proyecto | Qué contiene |
|---|---|
| `Funkos` | API REST: controladores, servicios, repositorios, EF Core, MongoDB, Redis, GraphQL, SignalR, validaciones, migraciones y datos semilla. |
| `Funkos.Web` | Web con Razor Pages (`Pages/`) y servicios cliente de la API (`Service/`). |
| `Funkos.Sharedd` | Código compartido entre la API y la web: DTOs, errores de dominio y el generador de ids estilo YouTube. |
| `Funkos.Test` | Tests unitarios y de integración (NUnit, Moq, FluentAssertions, Testcontainers). |
| `Funko.Client` | *(Fuera de la solución)* Proyecto Blazor WebAssembly con dos páginas HTML de prueba: `Pages/graphql.html` (cliente GraphQL) y `Pages/sinalR.html` (cliente SignalR). |
| `Funkos.Shared` | *(Fuera de la solución)* Plantilla básica de Razor Pages sin uso en la aplicación. |

### Capas de la API

```
Controller  →  Service (+ decorador con caché Redis)  →  Repository  →  DbContext / MongoDB
     ↑ DTOs (Create / Update / Response) + Mappers
Errores: patrón Result (CSharpFunctionalExtensions) + errores de dominio
```

---

## Tecnologías

| Área | Tecnología |
|---|---|
| Lenguaje y plataforma | C# · .NET 10 · ASP.NET Core |
| Web | Razor Pages · Bootstrap 5 · jQuery Validation |
| API | Controladores REST · Swagger/OpenAPI · Asp.Versioning · Rate limiting |
| Datos | Entity Framework Core + PostgreSQL · MongoDB Driver · Redis (StackExchange.Redis) |
| Validación | DataAnnotations · FluentValidation |
| Errores | CSharpFunctionalExtensions (`Result`) |
| Tiempo real | SignalR (con backplane en Redis) |
| GraphQL | HotChocolate |
| Seguridad | API: JWT Bearer (política `RequireAdmin`) · Web: autenticación por cookies, roles y política `SoloAdmin` · `PasswordHasher` (PBKDF2) |
| Estado en la web | Sesión de ASP.NET Core (`AddSession`) para el carrito · `TempData` para mensajes tras redirección |
| Logs | Serilog (consola y fichero) |
| Tests | NUnit · Moq · FluentAssertions · Testcontainers · EF Core InMemory |
| Contenedores | Docker · docker compose |

---

## Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) arrancado
- Herramienta de EF Core para las migraciones:
  ```powershell
  dotnet tool install --global dotnet-ef
  ```
- Puertos libres: **5432** (PostgreSQL), **27017** (MongoDB), **6379** (Redis), **5175** (API) y **5245** (web).

---

## Puesta en marcha

Todos los comandos se ejecutan desde la raíz del repositorio.

### 1. Levantar las bases de datos

```powershell
docker compose -f Funkos/compose.yaml up -d posgresql mongo redis
```

Esto arranca tres contenedores: `postgres_funkos`, `mongo-proveedores` y el de Redis. Espera a que estén *healthy*:

```powershell
docker ps
```

> Si otro proyecto ya está usando los puertos 5432 o 6379, para sus contenedores antes de este paso.

### 2. Configurar los secretos

Solo hace falta la primera vez: sigue los pasos de [Secretos (User Secrets)](#secretos-user-secrets).

### 3. Crear las tablas (migraciones de EF Core)

```powershell
dotnet ef database update --project Funkos
```

### 4. Arrancar la API

```powershell
dotnet run --project Funkos --launch-profile http
```

- API: <http://localhost:5175>
- Swagger: <http://localhost:5175/swagger>
- GraphQL: <http://localhost:5175/graphql>

En el primer arranque, y solo en Development, se insertan los [datos semilla](#datos-semilla).

### 5. Arrancar la web

En otra terminal:

```powershell
dotnet run --project Funkos.Web --launch-profile http
```

- Web: <http://localhost:5245>

Al arrancar, la web crea el [administrador inicial](#usuarios-login-y-roles) si todavía no existe ninguno: **`admin@funkos.com` / `Admin1234`**.

> **Orden importante:** arranca primero la API y después la web. Si lanzas las dos a la vez con `dotnet run`, ambas intentan compilar el proyecto `Funkos` al mismo tiempo y una falla porque el archivo está bloqueado. Desde Rider puedes arrancarlas una detrás de otra.

### (Opcional) API dentro de Docker

`compose.yaml` incluye también el servicio `funkos`, que construye la imagen de la API con el `Dockerfile` y la publica en el puerto **5000**. La web espera la API en el 5175 (`ApiBaseUrl`), así que si usas esta opción tendrás que cambiar esa URL.

---

## La web (Razor Pages)

| Ruta | Página | Qué hace |
|---|---|---|
| `/` | `Index` | Listado paginado de Funkos en tarjetas con imagen, categoría, precio y stock. Filtros por nombre, categoría, precio mínimo/máximo y stock mínimo. Botón **Detalles** para todos; **Editar** y **Eliminar** solo para Admin. |
| `/Detalles?id={id}` | `Detalles` | Ficha de solo lectura de un Funko (con el nombre de su categoría y su proveedor) y botón **Añadir al carrito**. Sin sesión, el botón lleva al login y luego vuelve aquí. |
| `/nuevo` | `Nuevo` | Formulario para crear un Funko: nombre, precio, stock, **desplegable de categoría**, **desplegable de proveedor** e imagen opcional. |
| `/editar?id={id}` | `Editar` | Formulario cargado con los datos actuales del Funko. Muestra la imagen actual y permite subir otra. |
| `/eliminar?id={id}` | `Eliminar` | Página de confirmación con los datos del Funko antes de borrarlo (borrado lógico en la API). |
| `/carrito` | `Carrito` | Carrito del usuario conectado: líneas, subtotales y total. Permite quitar un Funko o vaciar el carrito. Ver [Carrito de la compra](#carrito-de-la-compra). |
| `/LogIn` · `/LogOut` | `LogIn`, `LogOut` | Inicio y cierre de sesión (cookies). |
| `/Registrarse` | `Registrarse` | Crear una cuenta (sin sesión). Siempre con rol `User`. |
| `/MiZona` | `MiZona` | El usuario conectado ve y modifica sus propios datos y su contraseña. |
| `/AccesoDenegado` | `AccesoDenegado` | Se muestra cuando un usuario con sesión intenta entrar en una página de Admin. |

Permisos:

| Página | Quién puede entrar |
|---|---|
| `Index`, `Detalles`, `LogIn`, `Registrarse`, `AccesoDenegado` | Cualquiera |
| `Carrito`, `MiZona` | Usuarios con sesión |
| `Nuevo`, `Editar`, `Eliminar` | Solo **Admin** (política `SoloAdmin`) |

Los permisos se configuran en `Funkos.Web/Program.cs` con `options.Conventions.AuthorizePage(...)` y, además, con `[Authorize]` en cada `PageModel`. Ver [Usuarios, login y roles](#usuarios-login-y-roles).

### Cómo funciona una petición

1. **GET**: el navegador pide `/editar?id=3`. Se ejecuta `OnGetAsync`, que pide el Funko a la API (`GET api/funko/3`) y las listas de categorías y proveedores, rellena `Input` y devuelve la página.
2. **POST**: al enviar el formulario se ejecuta `OnPostAsync`.
   - Si fallan las validaciones (`ModelState.IsValid == false`), se vuelve a mostrar el formulario con los errores.
   - Si son correctas, se convierte `Input` en el DTO, se llama a la API (`PUT api/funko/3`) y, si todo va bien, se redirige al listado (patrón **Post-Redirect-Get**).
3. Si la API devuelve un error, se añade a `ModelState` y aparece arriba del formulario.

Detalles de implementación:

- Los formularios usan `enctype="multipart/form-data"` para poder enviar la imagen.
- Cada página tiene su propio modelo de formulario (`NuevoFunkoInput`, `EditarFunkoInput`) con DataAnnotations, separado de los DTOs de la API.
- Al eliminar, si la API devuelve un error se muestra en la propia página de confirmación.
- Los mensajes que tienen que sobrevivir a una redirección se guardan en `TempData["Exito"]` / `TempData["Error"]` y los pinta el parcial `Pages/Shared/_Mensajes.cshtml`.
- La barra de navegación (`_Layout.cshtml`) cambia según haya sesión o no: **Carrito**, **Log In** y **Registrarse** sin sesión; **Carrito**, **Mi Zona** y **Log Out** con sesión; **Nuevo Funko** solo para Admin.

---

## Usuarios, login y roles

La web tiene su propio sistema de usuarios guardado en PostgreSQL (tabla `Usuarios`, mismo `AppDbContext` que los Funkos).

| Pieza | Dónde |
|---|---|
| Modelo `Usuario` y enum `RolUsuario` (`Admin`, `User`) | `Funkos/Models` |
| Configuración EF (email único, rol guardado como texto) | `Funkos/Infrastructure/Data/DbContext/Configuration/UsuarioConfiguration.cs` |
| Migración | `Funkos/Migrations/20261209000000_AddUsuarios.cs` |
| Repositorio y servicio | `Funkos/Repositories/Usuario`, `Funkos/Service/Usuario` |
| Administrador inicial | `Funkos/Infrastructure/Data/AdminSeeder.cs` |
| Cookies, claims y políticas | `Funkos.Web/Auth`, `Funkos.Web/Program.cs` |
| Páginas | `Funkos.Web/Pages/LogIn`, `LogOut`, `Registrarse`, `MiZona`, `AccesoDenegado` |
| Regla de contraseña (mín. 8 caracteres, con letras y números) | `Funkos/Dto/Usuario/UsuarioDtos.cs` (`UsuarioReglas.PasswordRegex`) |

**Seguridad**

- Contraseñas guardadas con `PasswordHasher` de ASP.NET Core (PBKDF2 con sal). Nunca en texto plano ni en las vistas.
- Sesión con cookie `Funkos.Auth` (`HttpOnly`, 8 h con renovación). En cada petición se comprueba contra la BD: si el usuario ya no existe se cierra la sesión, y si cambian sus datos o su rol la cookie se actualiza.
- Autorización en el servidor con la política `SoloAdmin` sobre las páginas `Nuevo`, `Editar` y `Eliminar`, además de `[Authorize(Roles = "Admin")]` en cada PageModel.
- Registro público: la cuenta se crea siempre con rol `User` (el formulario no tiene campo de rol y el servicio lo fuerza).
- `MiZona`: el usuario solo puede editar sus propios datos (el Id sale de la cookie) y nunca su rol. Para cambiar la contraseña hay que escribir la actual.
- Sin sesión → redirección a `/LogIn?ReturnUrl=...`. Con sesión pero sin rol → `/AccesoDenegado`.
- Todos los formularios POST llevan token antiforgery (incluido el logout).
- Cada formulario tiene su propio modelo `Input` sin `Id` ni hash: no se pueden colar propiedades sensibles.

**Administrador inicial**

Al arrancar la web, si no existe ningún Admin, se crea uno como dato semilla con estas credenciales (constantes de `AdminSeeder.cs`):

| Email | Contraseña |
|---|---|
| `admin@funkos.com` | `Admin1234` |

Si ya hay un Admin no hace nada, así que nunca crea duplicados. Opcionalmente se pueden sobrescribir con la sección `AdminSeed` de la configuración (`AdminSeed:Email`, `AdminSeed:Password`, `AdminSeed:Nombre`, `AdminSeed:Apellido`), por User Secrets o variables de entorno (`AdminSeed__Email`...).

---

## Carrito de la compra

El carrito **no se guarda en la base de datos**: vive en la **sesión** del usuario, serializado como JSON.

| Pieza | Dónde | Qué hace |
|---|---|---|
| `LineaCarrito` | `Funkos.Web/Pages/Carrito.cshtml.cs` | Una línea: `FunkoId`, `Nombre`, `Precio`, `Cantidad`, `StockMaximo` y `Subtotal` (precio × cantidad). |
| `ICarritoService` / `CarritoService` | `Funkos.Web/Service/Carrito/` | Lee y escribe la lista de líneas en la sesión (clave `Funkos.Carrito`). |
| `CarritoModel` | `Funkos.Web/Pages/Carrito.cshtml(.cs)` | Página `/carrito` con los handlers `Anadir`, `Quitar` y `Vaciar`. |
| Configuración | `Funkos.Web/Program.cs` | `AddDistributedMemoryCache()`, `AddSession()`, `UseSession()`, `AddHttpContextAccessor()` y `AuthorizePage("/Carrito")`. |

**Cómo funciona**

1. En `Detalles`, el botón **Añadir al carrito** envía un POST a `/carrito?handler=Anadir&id={id}`.
2. `OnPostAnadirAsync` vuelve a pedir el Funko a la API y comprueba que existe y que tiene stock.
3. `CarritoService.Agregar`:
   - Si el Funko ya está en el carrito, suma 1 a la cantidad **sin pasar del stock** (`Math.Min`) y actualiza el precio y el stock.
   - Si no está, crea una línea nueva con cantidad 1.
4. Cada operación sigue el mismo ciclo: **leer el JSON de la sesión → deserializar → modificar la lista → serializar y guardar**.
5. **Quitar** elimina la línea entera; **Vaciar** borra la clave de la sesión.
6. Todos los handlers siguen el patrón **Post-Redirect-Get** y dejan el mensaje en `TempData`.

**Limitaciones**

- La sesión se guarda en memoria y caduca tras unos 20 minutos de inactividad: el carrito se pierde al cerrar sesión, al caducar o al reiniciar la web.
- El precio y el stock se copian al añadir. Si se implementa una compra real, habrá que validarlos de nuevo al confirmar.
- Todavía no hay proceso de compra (checkout).

---

## La API

Ruta base: `http://localhost:5175`. La documentación interactiva completa está en **Swagger**.

### Funkos — `api/funko`

| Método | Ruta | Descripción | Auth |
|---|---|---|---|
| GET | `/api/funko` | Listado paginado con filtros | Pública |
| GET | `/api/funko/{id}` | Un Funko por id | `RequireAdmin` * |
| POST | `/api/funko` | Crear (multipart/form-data, imagen opcional) | `RequireAdmin` * |
| PUT | `/api/funko/{id}` | Actualizar (multipart/form-data) | `RequireAdmin` * |
| DELETE | `/api/funko/{id}` | Borrado lógico | `RequireAdmin` * |

Parámetros de `GET /api/funko` (query string): `Name`, `Categoria`, `PrecioMin`, `PrecioMax`, `StockMin`, `IsDeleted`, `SortBy`, `Direction`, `Page` (empieza en 0) y `Size` (10 por defecto).

```http
GET http://localhost:5175/api/funko?Name=goku&Page=0&Size=5
```

### Categorías — `api/categoria`

| Método | Ruta | Auth |
|---|---|---|
| GET | `/api/categoria` | Pública |
| GET / POST / PUT / DELETE | `/api/categoria/{id}` | `RequireAdmin` |

### Proveedores — `api/proveedor` (MongoDB)

| Método | Ruta | Auth |
|---|---|---|
| GET | `/api/proveedor` | `RequireAdmin` * |
| GET / POST / PUT / DELETE | `/api/proveedor/{id}` | `RequireAdmin` |

\* **Temporalmente pública**: el `[Authorize]` está comentado (con la marca `TEMPORAL`) porque la web todavía no tiene login con JWT. Ver [notas](#notas-y-problemas-conocidos).

### Otros

| Recurso | Ruta |
|---|---|
| GraphQL (HotChocolate) | `/graphql` |
| SignalR (requiere autenticación) | `/hubs/notificaciones` → eventos como `FunkoCreado` |
| Imágenes estáticas | `/uploads/funkos/{archivo}` |

### Imágenes

- Se suben en el campo `Image` del formulario. Las valida `FileSystemStorageService`: tamaño máximo 5 MB y formato `.jpg`, `.jpeg`, `.png`, `.gif` o `.webp`.
- Se guardan en `Funkos/wwwroot/uploads/funkos` con un nombre único generado por la API.
- Si no se sube ninguna imagen, el Funko usa `default.png`.

---

## Datos semilla

`Funkos/Infrastructure/Data/DataSeeder.cs` se ejecuta al arrancar la API **en Development** y solo inserta datos si las tablas y la colección están vacías.

- **2 proveedores** en MongoDB: Funko Inc. y Hot Topic.
- **5 categorías**: Marvel, Disney, Anime, Gaming y Fútbol.
- **12 Funkos**, cada uno con su propia imagen (`wwwroot/uploads/funkos/seed_*`): Iron Man, Spider-Man, Thor, Mickey Mouse, Stitch, Buzz Lightyear, Goku, Naruto, Pikachu, Master Chief, Puyol y Messi.

Los ids no se escriben a mano:

- El `IdY` de cada categoría lo genera `YouTubeIdValueGenerator` cuando EF Core hace el `Add`.
- El `ObjectId` de cada proveedor lo genera MongoDB al insertarlo.
- Cada Funko se enlaza con los ids reales de su categoría y su proveedor.

**Volver a generar los datos semilla:** vacía las tablas `Funkos` y `Categoria` y la colección `Proveedores`, y arranca de nuevo la API.

### Administrador inicial

`Funkos/Infrastructure/Data/AdminSeeder.cs` se ejecuta al arrancar la **web** (en cualquier entorno) y crea el primer usuario Admin si no existe ninguno:

| Email | Contraseña | Nombre |
|---|---|---|
| `admin@funkos.com` | `Admin1234` | Administrador Funkos |

- Los valores son constantes de la clase (`EmailPorDefecto`, `PasswordPorDefecto`...). Si se define la sección `AdminSeed` en la configuración, tiene prioridad.
- Si ya hay un Admin, no hace nada. Si el email ya pertenece a un usuario normal, lo convierte en Admin sin cambiar su contraseña.
- Necesita la migración `AddUsuarios` aplicada (`dotnet ef database update --project Funkos`).

> Las credenciales están en el código para facilitar las pruebas en clase. En producción habría que cambiarlas o sacarlas a la configuración.

---

## Configuración

| Archivo | Clave | Para qué |
|---|---|---|
| `Funkos/appsettings*.json` | `ConnectionStrings:DefaultConnection` | Conexión a PostgreSQL |
| | `MongoDbSettings` | Conexión y nombre de la base de datos de MongoDB |
| | `Redis:ConnectionString` | Conexión a Redis |
| | `Jwt` (`Secret`, `Issuer`, `Audience`) | Firma y validación de tokens |
| | `Storage` | Carpeta, tamaño máximo y tipos de imagen permitidos |
| `Funkos.Web/appsettings.json` | `ApiBaseUrl` | URL de la API (por defecto `http://localhost:5175/`) |
| Secretos / variables de entorno de la web | `ConnectionStrings:DefaultConnection` | Conexión a PostgreSQL para los usuarios (compartida con la API) |
| | `AdminSeed` (`Email`, `Password`, `Nombre`, `Apellido`) | *Opcional.* Sustituye los datos del administrador inicial |

### Secretos (User Secrets)

Las cadenas de conexión y la clave JWT **no están en el repositorio**: en `appsettings.Development.json` aparecen vacías. La API las lee de **User Secrets**, un archivo que vive fuera del proyecto, en tu perfil de usuario, y que solo se carga en Development.

Después de clonar el repositorio, configúralas una vez. El usuario y la contraseña de las bases de datos deben ser los mismos que pusiste en `Funkos/compose.yaml`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=FunkosDb;Username=<usuario>;Password=<contraseña>" --project Funkos
```

```powershell
dotnet user-secrets set "MongoDbSettings:ConnectionString" "mongodb://<usuario>:<contraseña>@localhost:27017/ProvDb?authSource=admin" --project Funkos
```

```powershell
dotnet user-secrets set "Redis:ConnectionString" "localhost:6379" --project Funkos
```

```powershell
dotnet user-secrets set "Jwt:Secret" "<clave-de-al-menos-32-caracteres>" --project Funkos
```

La web (`Funkos.Web`) usa el **mismo `UserSecretsId`** que la API, así que lee la misma `ConnectionStrings:DefaultConnection` sin configurarla otra vez. El administrador inicial **no necesita secretos**: se crea con los [datos semilla](#administrador-inicial). Si aun así guardaste `AdminSeed:*` en User Secrets, se usarán esos valores; bórralos con `dotnet user-secrets clear --project Funkos.Web` si quieres volver a los de por defecto (ojo: esto borra todos los secretos compartidos con la API).

Para comprobar qué secretos hay guardados:

```powershell
dotnet user-secrets list --project Funkos
```

### Cultura de los números

Para que los decimales se lean bien con Windows en español:

- La **API** usa `InvariantCulture`, así que los números viajan con punto (`12.99`).
- La **web** usa `es-ES` pero con **punto decimal**, porque los `<input type="number">` del navegador siempre envían punto.

Sin este ajuste, el model binding interpretaba `"12.99"` como **1299**, porque en `es-ES` el punto es el separador de miles.

---

## Tests

```powershell
dotnet test
```

- Hay tests de servicios, repositorios, mappers, validaciones, caché, GraphQL, SignalR, middleware y controladores (integración).
- Los tests con **Testcontainers** (PostgreSQL y MongoDB) necesitan **Docker Desktop arrancado**.

---

## Notas y problemas conocidos

- **Autorización temporal**: en `FunkoController` (GET por id, POST, PUT, DELETE) y en `GET api/proveedor` el `[Authorize(Policy = "RequireAdmin")]` está comentado para poder usar la web sin login. Antes de entregar o desplegar hay que volver a activarlo: busca `TEMPORAL` en el código. La siguiente mejora sería añadir login con JWT a la web y enviar el token en la cabecera `Authorization: Bearer`.
- **Borrado de imágenes**: al cambiar la imagen de un Funko o al eliminarlo, la API borra el archivo anterior del disco (salvo `default.png`). Si se borra un Funko semilla y después se vuelven a generar los datos semilla, ese Funko aparecerá sin imagen.
- **Puertos compartidos**: si otro proyecto usa los mismos puertos de PostgreSQL o Redis, para sus contenedores antes de levantar los de Funkos.
- **Archivos bloqueados al compilar** (`MSB3027`): significa que hay una instancia de la API o de la web ejecutándose. Párala antes de volver a compilar.
- **Carrito – botones Quitar y Vaciar**: en `Carrito.cshtml` los formularios usan `asp-page="/Carrito/Index"`, una página que no existe. Hay que cambiarlo por `asp-page="/Carrito"` para que funcionen.
- **`Detalles.cshtml.cs`**: queda un handler antiguo `OnPostAddToCartAsync` que no añade nada al carrito. La vista ya no lo usa (envía a `/carrito?handler=Anadir`), así que se puede borrar.
- **Enlace de la imagen en `Index`**: la imagen de cada tarjeta enlaza a `./detalles` sin `asp-route-id`, por lo que vuelve al listado. El botón **Detalles** sí funciona.
- **`Funkos.Web/appsettings.json`**: `ConnectionStrings` está dentro de `Logging`, así que no se lee. La conexión sale de User Secrets.
- **`Funkos/Email/Seervice/EmailService.cs`**: clase vacía, todavía sin implementar.
- **Tests**: `AppDbContext.Tests.cs` usa una clase `SeedIdentityData` que ya no existe en el código (se quitó Identity en la migración `QuitarIdentity`).

---

## Repositorio

<https://github.com/NizarSaidi/Funkos-RazorPages>
