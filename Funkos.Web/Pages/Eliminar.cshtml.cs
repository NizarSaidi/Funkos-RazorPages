using Funkos.Service;
using Funkos.Sharedd.Dtos.Funkos;
using Funkos.Web.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Funkos.Web.Pages;

/// <summary>
/// Página de confirmación antes de eliminar un Funko.
/// GET  /eliminar?id=5 -> carga los datos del Funko para confirmar.
/// POST /eliminar?id=5 -> elimina el Funko y vuelve al listado.
/// </summary>
[Authorize(Roles = Politicas.RolAdmin)]
public class Eliminar(IFunkoService funkoService) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public long Id { get; set; }

    public FunkosDtoResponse? Funko { get; set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await funkoService.GetByIdAsync(Id, cancellationToken);
        if (result.IsFailure)
        {
            return RedirectToPage("./Index");
        }

        Funko = result.Value;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Ajusta el método según tu IFunkoService (p. ej. DeleteAsync(Id, cancellationToken))
        var result = await funkoService.DeleteAsync(Id, cancellationToken);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error.Message);

            var funkoResult = await funkoService.GetByIdAsync(Id, cancellationToken);
            if (funkoResult.IsSuccess)
            {
                Funko = funkoResult.Value;
            }

            return Page();
        }

        return RedirectToPage("./Index");
    }
}