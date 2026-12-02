using System.ComponentModel.DataAnnotations;
using Funkos.Sharedd.Validators.idGenerator;


namespace Funkos.Sharedd.Dtos.Categorias;
public record CategoriaUpdateDto
{
    [IdYoutube]
    public string? IdY { get; set; }
    
    [Required (ErrorMessage =  "El nombre de la categoria es obligatoria")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "El nombre de la categoria no puede superar los 200 caracteres y debe ser superior a 1")]
    public required string Name { get; set; } = string.Empty;
    
    [Required (ErrorMessage =  "La descripción de la categoria es obligatoria")]
    [StringLength(300, MinimumLength = 1, ErrorMessage = "La descripción de la categoria no puede superar los 300 caracteres y debe ser superior a 1")]
    public required string Descripcion  { get; set; }
}