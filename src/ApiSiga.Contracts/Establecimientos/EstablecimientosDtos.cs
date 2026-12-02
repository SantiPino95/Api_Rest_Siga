// ============================================================================
// DTOs de establecimientos. Un establecimiento pertenece a una empresa y
// contiene potreros. Es la unidad geográfica que se asigna a los operarios.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Establecimientos;

/// <summary>Establecimiento rural de una empresa.</summary>
public sealed record EstablecimientoDto(
    Guid Id,
    Guid EmpresaId,
    string EmpresaNombre,
    string Nombre,
    string? Ubicacion,
    string? Responsables,
    double? SuperficieHa,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un establecimiento.</summary>
public sealed class CrearEstablecimientoDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "La ubicación no puede superar 200 caracteres.")]
    public string? Ubicacion { get; set; }

    [StringLength(500, ErrorMessage = "Los responsables no pueden superar 500 caracteres.")]
    public string? Responsables { get; set; }

    [Range(0, 100000, ErrorMessage = "La superficie debe estar entre 0 y 100000 hectáreas.")]
    public double? SuperficieHa { get; set; }
}

/// <summary>Cuerpo para actualizar un establecimiento.</summary>
public sealed class ActualizarEstablecimientoDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "La ubicación no puede superar 200 caracteres.")]
    public string? Ubicacion { get; set; }

    [StringLength(500, ErrorMessage = "Los responsables no pueden superar 500 caracteres.")]
    public string? Responsables { get; set; }

    [Range(0, 100000, ErrorMessage = "La superficie debe estar entre 0 y 100000 hectáreas.")]
    public double? SuperficieHa { get; set; }

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
