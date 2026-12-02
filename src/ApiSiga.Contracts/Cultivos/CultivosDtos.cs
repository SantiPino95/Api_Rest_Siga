// ============================================================================
// DTOs de cultivos. Cada empresa mantiene su propia lista de cultivos.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Cultivos;

/// <summary>Cultivo configurado por una empresa (soja, trigo, maíz, etc.).</summary>
public sealed record CultivoDto(
    Guid Id,
    Guid EmpresaId,
    string Nombre,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un cultivo.</summary>
public sealed class CrearCultivoDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Cuerpo para actualizar un cultivo.</summary>
public sealed class ActualizarCultivoDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
