// ============================================================================
// DTOs de potreros. Un potrero es una parcela dentro de un establecimiento;
// es la unidad sobre la que se registran campañas y eventos.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Potreros;

/// <summary>Potrero de un establecimiento.</summary>
public sealed record PotreroDto(
    Guid Id,
    Guid EmpresaId,
    Guid EstablecimientoId,
    string EstablecimientoNombre,
    string Nombre,
    double? SuperficieHa,
    string? Limites,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un potrero.</summary>
public sealed class CrearPotreroDto
{
    [Required(ErrorMessage = "El establecimiento es obligatorio.")]
    public Guid EstablecimientoId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Range(0, 100000, ErrorMessage = "La superficie debe estar entre 0 y 100000 hectáreas.")]
    public double? SuperficieHa { get; set; }

    [StringLength(1000, ErrorMessage = "Los límites no pueden superar 1000 caracteres.")]
    public string? Limites { get; set; }
}

/// <summary>Cuerpo para actualizar un potrero.</summary>
public sealed class ActualizarPotreroDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El establecimiento es obligatorio.")]
    public Guid EstablecimientoId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Range(0, 100000, ErrorMessage = "La superficie debe estar entre 0 y 100000 hectáreas.")]
    public double? SuperficieHa { get; set; }

    [StringLength(1000, ErrorMessage = "Los límites no pueden superar 1000 caracteres.")]
    public string? Limites { get; set; }

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
