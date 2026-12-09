using System.Text.Json;
using Funkos.Sharedd.Dtos.Funkos;
using Funkos.Web.Pages.Carrito;

namespace Funkos.Web.Service.Carrito;

public class CarritoService(IHttpContextAccessor httpContextAccessor) : ICarritoService
{
    private const string SessionKey = "Funkos.Carrito";

    private ISession Session =>
        httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("No hay un HttpContext activo con sesión disponible.");

    public IReadOnlyList<LineaCarrito> ObtenerLineas() => LeerLineas();

    public LineaCarrito Agregar(FunkosDtoResponse funko)
    {
        var lineas = LeerLineas();
        var existente = lineas.FirstOrDefault(l => l.FunkoId == funko.Id);

        if (existente is not null)
        {
            var nuevaCantidad = Math.Min(existente.Cantidad + 1, funko.Stock);
            existente.Cantidad = nuevaCantidad;
            existente.Precio = funko.Precio;
            existente.StockMaximo = funko.Stock;
            GuardarLineas(lineas);
            return existente;
        }

        var nuevaLinea = new LineaCarrito
        {
            FunkoId = funko.Id,
            Nombre = funko.Name,
            Precio = funko.Precio,
            Cantidad = 1,
            StockMaximo = funko.Stock
        };

        lineas.Add(nuevaLinea);
        GuardarLineas(lineas);
        return nuevaLinea;
    }

    public bool Quitar(long funkoId)
    {
        var lineas = LeerLineas();
        var eliminados = lineas.RemoveAll(l => l.FunkoId == funkoId);
        if (eliminados == 0)
        {
            return false;
        }

        GuardarLineas(lineas);
        return true;
    }

    public void Vaciar() => Session.Remove(SessionKey);

    private List<LineaCarrito> LeerLineas()
    {
        var json = Session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<LineaCarrito>>(json) ?? [];
    }

    private void GuardarLineas(List<LineaCarrito> lineas)
    {
        var json = JsonSerializer.Serialize(lineas);
        Session.SetString(SessionKey, json);
    }

}