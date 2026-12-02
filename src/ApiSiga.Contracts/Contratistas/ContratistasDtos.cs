// ============================================================================
// DTOs de contratistas. Un contratista puede existir sin cuenta de acceso, o
// estar vinculado a un usuario con rol Contratista para que pueda usar la app.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Contratistas;

/// <summary>Contratista de una empresa, con los datos de su usuario si está vinculado.</summary>
public sealed record ContratistaDto(
    Guid Id,
    Guid EmpresaId,
    string Nombre,
    Guid? UsuarioId,
    string? UsuarioNombre,
    string? UsuarioEmail,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un contratista.</summary>
public sealed class CrearContratistaDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cuenta de acceso opcional con rol Contratista.</summary>
    public Guid? UsuarioId { get; set; }
}

/// <summary>Cuerpo para actualizar un contratista.</summary>
public sealed class ActualizarContratistaDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    public Guid? UsuarioId { get; set; }
    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
