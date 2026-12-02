using Funkos.Sharedd.Dtos.Funkos;

namespace Funkos.Sharedd.Dtos.Categorias;

public record CategoriaWithFunkosResponseDto(
    
    string IdY,
    
    string Name,
    
    string Descripcion,
    
    ICollection<FunkoParaCategoriaDto> Funkos,
    
    DateTime CreateAt,
    
    DateTime? UpdateAt
    );