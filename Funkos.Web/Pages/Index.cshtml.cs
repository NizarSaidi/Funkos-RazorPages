using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

public class IndexModel : PageModel
{
    /*
     * En cada página Razor traducimos los GET y POST a los verbos de la API. EJ: aqui en Index, con listado y borrado de funkos:
        OnGetAsync() llama a apiService.GetAllAsync().
        OnPostDeleteAsync(id) llama a apiService.DeleteAsync(id) y hace return RedirectToPage();.
     */
    
    public void OnGet()
    {
    }
}