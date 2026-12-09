using System.ComponentModel.DataAnnotations;
using Funkos.Sharedd.Validators.idGenerator;
using Microsoft.AspNetCore.Http;

namespace Funkos.Sharedd.Dtos.Funkos;

public record FunkoUpdateDto
{
    public long Id { get; set; }
    
    [Required (ErrorMessage =  "El nombre del funko es obligatorio")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "El nombre del Funko no puede superar los 100 caracteres y debe ser superior a 1")]
    public required string Name { get; set; } = string.Empty;
    
    [Required (ErrorMessage =  "El precio del funko es obligatorio")]
    [Range(1, 10000, ErrorMessage = "El precio debe ser mayor a 0 con limite de 10000 €")]
    public required decimal Precio  { get; set; } = 0;
    
    [IdYoutube]
    public required string CategoriaId { get; set; }
    
    [RegularExpression(@"^[0-9a-fA-F]{24}$", ErrorMessage =  "Formato invalido de ID")]
    public required string ProveedorId { get; set; }
    
    [Range(1, int.MaxValue, ErrorMessage = "Inserte un stock mayor que 0")]
    public required int Stock { get; set; }
    
    // Sin [Url] ni [MaxLength]: son para textos y fallan sobre un archivo.
    // El tamaño y el tipo de la imagen ya los valida FileSystemStorageService.
    public IFormFile? Image { get; set; }
}

public record FunkoPatchDto
{
    public long Id { get; set; }
    
    [StringLength(100, MinimumLength = 1, ErrorMessage = "El nombre del Funko no puede superar los 100 caracteres y debe ser superior a 1")]
    public string? Name { get; set; } 
    
    [Range(1, 10000, ErrorMessage = "El precio debe ser mayor a 0 con limite de 10000 €")]
    public decimal? Precio  { get; set; } 
    
    [IdYoutube]
    public string? CategoriaId { get; set; }
    
    [RegularExpression(@"^[0-9a-fA-F]{24}$", ErrorMessage =  "Formato invalido de ID")]
    public string? ProveedorId { get; set; }
    
    [Range(1, int.MaxValue, ErrorMessage = "Inserte un stock mayor que 0")]
    public int? Stock { get; set; }
    
    public IFormFile? Image { get; set; }
}