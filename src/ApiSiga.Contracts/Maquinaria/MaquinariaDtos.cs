// ============================================================================
// DTOs de maquinaria. Cada máquina tiene un costo por hora que se usa para
// calcular los costos de las tareas.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Maquinaria;

/// <summary>Máquina o implemento agrícola de una empresa.</summary>
public sealed record MaquinariaDto(
    Guid Id,
    Guid EmpresaId,
    string Nombre,
    string? Identificacion,
    decimal? CostoHora,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear una máquina.</summary>
public sealed class CrearMaquinariaDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "La identificación no puede superar 60 caracteres.")]
    public string? Identificacion { get; set; }

    [Range(0, 999999999, ErrorMessage = "El costo por hora no puede ser negativo.")]
    public decimal? CostoHora { get; set; }
}

/// <summary>Cuerpo para actualizar una máquina.</summary>
public sealed class ActualizarMaquinariaDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "La identificación no puede superar 60 caracteres.")]
    public string? Identificacion { get; set; }

    [Range(0, 999999999, ErrorMessage = "El costo por hora no puede ser negativo.")]
    public decimal? CostoHora { get; set; }

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
