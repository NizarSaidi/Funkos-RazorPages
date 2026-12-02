using System.Net;
using System.Net.Http.Headers;
using CSharpFunctionalExtensions;
using Funkos.Errors;
using Funkos.Service;
using Funkos.Sharedd.Dtos.Common;
using Funkos.Sharedd.Dtos.Funkos;
using Funkos.Sharedd.Error;

namespace Funkos.Web.Service;

public class FunkoApiService(
    HttpClient httpClient,
    ILogger<FunkoApiService> logger) : IFunkoService
{
    public async Task<Result<PagedResult<FunkosDtoResponse>, DomainErrors>> FindAllPagedAsync(
        FunkoFilterDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var query = BuildFilterQuery(dto);
            var response = await httpClient.GetAsync($"api/funko{query}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<PagedResult<FunkosDtoResponse>>(response, cancellationToken);
            }

            var pagedResult = await response.Content
                .ReadFromJsonAsync<PagedResult<FunkosDtoResponse>>(cancellationToken);

            if (pagedResult is null)
            {
                return Result.Failure<PagedResult<FunkosDtoResponse>, DomainErrors>(
                    FunkoError.BadRequest("Respuesta vacía al obtener Funkos paginados."));
            }

            return Result.Success<PagedResult<FunkosDtoResponse>, DomainErrors>(pagedResult);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al consultar Funkos paginados");
            return Result.Failure<PagedResult<FunkosDtoResponse>, DomainErrors>(
                FunkoError.BadRequest("No se pudo conectar con la API de Funkos."));
        }
    }

    public async Task<Result<FunkosDtoResponse, DomainErrors>> GetByIdAsync(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.GetAsync($"api/funko/{id}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<FunkosDtoResponse>(response, cancellationToken);
            }

            var funko = await response.Content
                .ReadFromJsonAsync<FunkosDtoResponse>(cancellationToken);

            if (funko is null)
            {
                return Result.Failure<FunkosDtoResponse, DomainErrors>(FunkoError.NotFound(id));
            }

            return Result.Success<FunkosDtoResponse, DomainErrors>(funko);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al obtener el Funko {Id}", id);
            return Result.Failure<FunkosDtoResponse, DomainErrors>(
                FunkoError.BadRequest("No se pudo conectar con la API de Funkos."));
        }
    }

    public async Task<Result<FunkosDtoResponse, DomainErrors>> AddAsync(
        FunkoCreateDto newFunko,
        CancellationToken cancellationToken)
    {
        try
        {
            using var content = BuildCreateMultipartContent(newFunko);
            var response = await httpClient.PostAsync("api/funko", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<FunkosDtoResponse>(response, cancellationToken);
            }

            var created = await response.Content
                .ReadFromJsonAsync<FunkosDtoResponse>(cancellationToken);

            if (created is null)
            {
                return Result.Failure<FunkosDtoResponse, DomainErrors>(
                    FunkoError.BadRequest("La API no devolvió el Funko creado."));
            }

            return Result.Success<FunkosDtoResponse, DomainErrors>(created);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al crear Funko");
            return Result.Failure<FunkosDtoResponse, DomainErrors>(
                FunkoError.BadRequest("No se pudo conectar con la API de Funkos."));
        }
    }

    public async Task<Result<FunkosDtoResponse, DomainErrors>> UpdateAsync(
        long id,
        FunkoUpdateDto updatedFunko,
        CancellationToken cancellationToken)
    {
        try
        {
            using var content = BuildUpdateMultipartContent(updatedFunko);
            var response = await httpClient.PutAsync($"api/funko/{id}", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<FunkosDtoResponse>(response, cancellationToken);
            }

            var updated = await response.Content
                .ReadFromJsonAsync<FunkosDtoResponse>(cancellationToken);

            if (updated is null)
            {
                return Result.Failure<FunkosDtoResponse, DomainErrors>(FunkoError.NotFound(id));
            }

            return Result.Success<FunkosDtoResponse, DomainErrors>(updated);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al actualizar el Funko {Id}", id);
            return Result.Failure<FunkosDtoResponse, DomainErrors>(
                FunkoError.BadRequest("No se pudo conectar con la API de Funkos."));
        }
    }

    public async Task<Result<FunkosDtoResponse, DomainErrors>> UpdatePartialAsync(
        long id,
        FunkoPatchDto updatedFunko,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.PatchAsJsonAsync(
                $"api/funko/{id}", updatedFunko, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<FunkosDtoResponse>(response, cancellationToken);
            }

            var patched = await response.Content
                .ReadFromJsonAsync<FunkosDtoResponse>(cancellationToken);

            if (patched is null)
            {
                return Result.Failure<FunkosDtoResponse, DomainErrors>(FunkoError.NotFound(id));
            }

            return Result.Success<FunkosDtoResponse, DomainErrors>(patched);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al aplicar PATCH al Funko {Id}", id);
            return Result.Failure<FunkosDtoResponse, DomainErrors>(
                FunkoError.BadRequest("No se pudo conectar con la API de Funkos."));
        }
    }

    public async Task<Result<bool, DomainErrors>> DeleteAsync(
        long id,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.DeleteAsync($"api/funko/{id}", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return await MapHttpErrorAsync<bool>(response, cancellationToken);
            }

            return Result.Success<bool, DomainErrors>(true);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "Error de red al eliminar el Funko {Id}", id);
            return Result.Failure<bool, DomainErrors>(
                FunkoError.BadRequest("No se pudo conectar con la API de Funkos."));
        }
    }

    private static string BuildFilterQuery(FunkoFilterDto dto)
    {
        var queryParams = new List<string>
        {
            $"Page={dto.Page}",
            $"Size={dto.Size}"
        };

        if (!string.IsNullOrWhiteSpace(dto.Name))
            queryParams.Add($"Name={Uri.EscapeDataString(dto.Name)}");

        if (!string.IsNullOrWhiteSpace(dto.Categoria))
            queryParams.Add($"Categoria={Uri.EscapeDataString(dto.Categoria)}");

        if (dto.PrecioMin.HasValue)
            queryParams.Add($"PrecioMin={dto.PrecioMin.Value}");

        if (dto.PrecioMax.HasValue)
            queryParams.Add($"PrecioMax={dto.PrecioMax.Value}");

        if (dto.StockMin.HasValue)
            queryParams.Add($"StockMin={dto.StockMin.Value}");

        if (dto.IsDeleted.HasValue)
            queryParams.Add($"IsDeleted={dto.IsDeleted.Value}");

        if (!string.IsNullOrWhiteSpace(dto.SortBy))
            queryParams.Add($"SortBy={Uri.EscapeDataString(dto.SortBy)}");

        if (!string.IsNullOrWhiteSpace(dto.Direction))
            queryParams.Add($"Direction={Uri.EscapeDataString(dto.Direction)}");

        return "?" + string.Join("&", queryParams);
    }

    private static MultipartFormDataContent BuildCreateMultipartContent(FunkoCreateDto dto)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(dto.Name ?? string.Empty), nameof(dto.Name));
        content.Add(new StringContent(dto.Precio.ToString(System.Globalization.CultureInfo.InvariantCulture)), nameof(dto.Precio));
        content.Add(new StringContent(dto.Stock.ToString()), nameof(dto.Stock));

        if (!string.IsNullOrWhiteSpace(dto.CategoriaId))
            content.Add(new StringContent(dto.CategoriaId), nameof(dto.CategoriaId));

        if (!string.IsNullOrWhiteSpace(dto.ProveedorId))
            content.Add(new StringContent(dto.ProveedorId), nameof(dto.ProveedorId));

        if (dto.Image is { Length: > 0 })
        {
            var streamContent = new StreamContent(dto.Image.OpenReadStream());
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                dto.Image.ContentType ?? "application/octet-stream");
            content.Add(streamContent, nameof(dto.Image), dto.Image.FileName);
        }

        return content;
    }

    private static MultipartFormDataContent BuildUpdateMultipartContent(FunkoUpdateDto dto)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(dto.Name ?? string.Empty), nameof(dto.Name));
        content.Add(new StringContent(dto.Precio.ToString(System.Globalization.CultureInfo.InvariantCulture)), nameof(dto.Precio));
        content.Add(new StringContent(dto.Stock.ToString()), nameof(dto.Stock));

        if (!string.IsNullOrWhiteSpace(dto.CategoriaId))
            content.Add(new StringContent(dto.CategoriaId), nameof(dto.CategoriaId));

        if (!string.IsNullOrWhiteSpace(dto.ProveedorId))
            content.Add(new StringContent(dto.ProveedorId), nameof(dto.ProveedorId));

        if (dto.Image is { Length: > 0 })
        {
            var streamContent = new StreamContent(dto.Image.OpenReadStream());
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                dto.Image.ContentType ?? "application/octet-stream");
            content.Add(streamContent, nameof(dto.Image), dto.Image.FileName);
        }

        return content;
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
            HttpStatusCode.NotFound => FunkoError.NotFound(message),
            _ => FunkoError.BadRequest(message)
        };

        return Result.Failure<T, DomainErrors>(error);
    }
}