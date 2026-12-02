// ============================================================================
// DTOs de insumos. Un insumo es un material que se usa en las tareas
// (semilla, fertilizante, agroquímico, etc.) y tiene un precio unitario.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Insumos;

/// <summary>Insumo configurado por una empresa.</summary>
public sealed record InsumoDto(
    Guid Id,
    Guid EmpresaId,
    string Nombre,
    string Unidad,
    decimal? PrecioUnitario,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un insumo.</summary>
public sealed class CrearInsumoDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La unidad es obligatoria.")]
    [StringLength(30, ErrorMessage = "La unidad no puede superar 30 caracteres.")]
    public string Unidad { get; set; } = "unidad";

    [Range(0, 999999999, ErrorMessage = "El precio no puede ser negativo.")]
    public decimal? PrecioUnitario { get; set; }
}

/// <summary>Cuerpo para actualizar un insumo.</summary>
public sealed class ActualizarInsumoDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La unidad es obligatoria.")]
    [StringLength(30, ErrorMessage = "La unidad no puede superar 30 caracteres.")]
    public string Unidad { get; set; } = "unidad";

    [Range(0, 999999999, ErrorMessage = "El precio no puede ser negativo.")]
    public decimal? PrecioUnitario { get; set; }

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
