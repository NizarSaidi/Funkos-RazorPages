using System.Net;
using CSharpFunctionalExtensions;
using Funkos.Errors;
using Funkos.Service.Categoria;
using Funkos.Sharedd.Dtos.Categorias;
using Funkos.Sharedd.Error;

namespace Funkos.Web.Service;

public class CategoriaHttpClientService(
    HttpClient httpClient,
    ILogger<CategoriaHttpClientService> logger) : ICategoriaService
{
    public async Task<Result<List<CategoriaDtoResponse>, DomainErrors>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.GetAsync("api/categoria", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<List<CategoriaDtoResponse>>(response, cancellationToken);
            }

            var categorias = await response.Content
                .ReadFromJsonAsync<List<CategoriaDtoResponse>>(cancellationToken) ?? [];

            return Result.Success<List<CategoriaDtoResponse>, DomainErrors>(categorias);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al obtener categorías");
            return Result.Failure<List<CategoriaDtoResponse>, DomainErrors>(
                CategoriaError.BadRequest("No se pudo conectar con la API de categorías."));
        }
    }

    public async Task<Result<CategoriaWithFunkosResponseDto, DomainErrors>> GetByIdAsync(
        string id,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.GetAsync($"api/categoria/{Uri.EscapeDataString(id)}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<CategoriaWithFunkosResponseDto>(response, cancellationToken);
            }

            var categoria = await response.Content
                .ReadFromJsonAsync<CategoriaWithFunkosResponseDto>(cancellationToken);

            if (categoria is null)
            {
                return Result.Failure<CategoriaWithFunkosResponseDto, DomainErrors>(CategoriaError.NotFound(id));
            }

            return Result.Success<CategoriaWithFunkosResponseDto, DomainErrors>(categoria);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al obtener la categoría {Id}", id);
            return Result.Failure<CategoriaWithFunkosResponseDto, DomainErrors>(
                CategoriaError.BadRequest("No se pudo conectar con la API de categorías."));
        }
    }

    public async Task<Result<CategoriaDtoResponse, DomainErrors>> AddAsync(
        CategoriaCreateDto newCat,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.PostAsJsonAsync("api/categoria", newCat, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<CategoriaDtoResponse>(response, cancellationToken);
            }

            var created = await response.Content
                .ReadFromJsonAsync<CategoriaDtoResponse>(cancellationToken);

            if (created is null)
            {
                return Result.Failure<CategoriaDtoResponse, DomainErrors>(
                    CategoriaError.BadRequest("La API no devolvió la categoría creada."));
            }

            return Result.Success<CategoriaDtoResponse, DomainErrors>(created);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al crear categoría");
            return Result.Failure<CategoriaDtoResponse, DomainErrors>(
                CategoriaError.BadRequest("No se pudo conectar con la API de categorías."));
        }
    }

    public async Task<Result<CategoriaDtoResponse, DomainErrors>> UpdateAsync(
        string id,
        CategoriaUpdateDto updatedCat,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.PutAsJsonAsync(
                $"api/categoria/{Uri.EscapeDataString(id)}", updatedCat, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<CategoriaDtoResponse>(response, cancellationToken);
            }

            var updated = await response.Content
                .ReadFromJsonAsync<CategoriaDtoResponse>(cancellationToken);

            if (updated is null)
            {
                return Result.Failure<CategoriaDtoResponse, DomainErrors>(CategoriaError.NotFound(id));
            }

            return Result.Success<CategoriaDtoResponse, DomainErrors>(updated);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al actualizar la categoría {Id}", id);
            return Result.Failure<CategoriaDtoResponse, DomainErrors>(
                CategoriaError.BadRequest("No se pudo conectar con la API de categorías."));
        }
    }

    public async Task<Result<bool, DomainErrors>> DeleteAsync(
        string id,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.DeleteAsync(
                $"api/categoria/{Uri.EscapeDataString(id)}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<bool>(response, cancellationToken);
            }

            return Result.Success<bool, DomainErrors>(true);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al eliminar la categoría {Id}", id);
            return Result.Failure<bool, DomainErrors>(
                CategoriaError.BadRequest("No se pudo conectar con la API de categorías."));
        }
    }

    private static async Task<Result<T, DomainErrors>> MapHttpErrorAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = string.IsNullOrWhiteSpace(body)
            ? $"Error HTTP {(int)response.StatusCode} ({response.ReasonPhrase})"
            : body;

        DomainErrors error = response.StatusCode switch
        {
            HttpStatusCode.NotFound => CategoriaError.NotFound(message),
            HttpStatusCode.Conflict => CategoriaError.BadRequest(message),
            _ => CategoriaError.BadRequest(message)
        };

        return Result.Failure<T, DomainErrors>(error);
    }
}