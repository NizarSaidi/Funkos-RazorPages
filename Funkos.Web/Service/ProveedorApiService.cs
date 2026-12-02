using System.Text.Json;
using CSharpFunctionalExtensions;
using Funkos.Dto.Proveedor;
using Funkos.Errors;
using Funkos.Sharedd.Error;

namespace Funkos.Web.Service;

/// <summary>
/// Cliente HTTP de la API de proveedores. Solo hace falta leer la lista
/// para rellenar el desplegable de Nuevo y Editar.
/// </summary>
public class ProveedorApiService(HttpClient httpClient, ILogger<ProveedorApiService> logger)
{
    /// <summary>GET api/proveedor: devuelve todos los proveedores.</summary>
    public async Task<Result<List<ProveedorDtoResponse>, DomainErrors>> GetAllAsync(CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.GetAsync("api/proveedor", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return Result.Failure<List<ProveedorDtoResponse>, DomainErrors>(
                    ProveedorError.BadRequest($"Error HTTP {(int)response.StatusCode} al obtener los proveedores."));
            }

            var proveedores = await response.Content
                .ReadFromJsonAsync<List<ProveedorDtoResponse>>(cancellationToken) ?? [];

            return Result.Success<List<ProveedorDtoResponse>, DomainErrors>(proveedores);
        }
        catch (JsonException)
        {
            // Si no hay proveedores, la API devuelve el texto "Aún no hay Proveedores" en vez de una lista
            return Result.Success<List<ProveedorDtoResponse>, DomainErrors>([]);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al obtener proveedores");
            return Result.Failure<List<ProveedorDtoResponse>, DomainErrors>(
                ProveedorError.BadRequest("No se pudo conectar con la API de proveedores."));
        }
    }
}
