using Funkos.Sharedd.Dtos.Funkos;

namespace Funkos.Web.Service;

public class FunkoApiService(HttpClient httpClient)
{
    public async Task<List<FunkosDtoResponse>> GetAllAsync()
    {
        return await httpClient.GetFromJsonAsync<List<FunkosDtoResponse>>("api/funko") ?? [];
    }

    public async Task<FunkosDtoResponse?> GetByIdAsync(Guid id)
    {
        return await httpClient.GetFromJsonAsync<FunkosDtoResponse>($"api/funko/{id}");
    }

    public async Task<bool> CreateAsync(FunkoCreateDto dto)
    {
        var response = await httpClient.PostAsJsonAsync("api/funko", dto);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateAsync(Guid id, FunkoUpdateDto dto)
    {
        var response = await httpClient.PutAsJsonAsync($"api/funko/{id}", dto);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var response = await httpClient.DeleteAsync($"api/funko/{id}");
        return response.IsSuccessStatusCode;
    }
}