// ============================================================================
// DTOs de empresas. La empresa es la raíz del aislamiento multi-empresa:
// casi todos los datos del sistema pertenecen a una empresa.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Empresas;

/// <summary>Empresa agropecuaria registrada en el sistema.</summary>
public sealed record EmpresaDto(
    Guid Id,
    string Nombre,
    string? RazonSocial,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear una empresa. Solo el administrador general puede hacerlo.</summary>
public sealed class CrearEmpresaDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "La razón social no puede superar 150 caracteres.")]
    public string? RazonSocial { get; set; }
}

/// <summary>Cuerpo para actualizar una empresa.</summary>
public sealed class ActualizarEmpresaDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>null conserva el valor actual; una cadena vacía limpia la razón social.</summary>
    [StringLength(150, ErrorMessage = "La razón social no puede superar 150 caracteres.")]
    public string? RazonSocial { get; set; }

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
