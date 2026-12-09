using Funkos.Sharedd.Dtos.Funkos;
using Funkos.Web.Pages;


namespace Funkos.Web.Service.Carrito;

public interface ICarritoService
{
    IReadOnlyList<LineaCarrito> ObtenerLineas();
    
    LineaCarrito Agregar(FunkosDtoResponse funko);
    
    bool Quitar(long funkoId);
    
    void Vaciar();
}