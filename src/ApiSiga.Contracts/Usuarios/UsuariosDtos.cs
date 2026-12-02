// ============================================================================
// DTOs de usuarios. Un usuario es una cuenta que puede iniciar sesión. Pertenece
// a una empresa (salvo el administrador general) y puede tener establecimientos
// asignados que limitan qué datos ve.
// ============================================================================

using System.ComponentModel.DataAnnotations;
using ApiSiga.Contracts.Seguridad;

namespace ApiSiga.Contracts.Usuarios;

/// <summary>Establecimiento asignado a un usuario (versión reducida para listados).</summary>
public sealed record EstablecimientoAsignadoDto(Guid Id, string Nombre);

/// <summary>Usuario completo con su empresa y los establecimientos que tiene asignados.</summary>
public sealed record UsuarioDto(
    Guid Id,
    string Nombre,
    string Email,
    RolUsuario Rol,
    bool Activo,
    Guid? EmpresaId,
    string? EmpresaNombre,
    IReadOnlyList<EstablecimientoAsignadoDto> Establecimientos,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un usuario. La contraseña se guarda cifrada (hash).</summary>
public sealed class CrearUsuarioDto
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(256, ErrorMessage = "El correo no puede superar 256 caracteres.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    public string Contrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es obligatorio.")]
    public RolUsuario? Rol { get; set; }

    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    public List<Guid> EstablecimientoIds { get; set; } = [];
}

/// <summary>Cuerpo para actualizar un usuario existente.</summary>
public sealed class ActualizarUsuarioDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El rol es obligatorio.")]
    public RolUsuario? Rol { get; set; }

    public bool Activo { get; set; } = true;

    /// <summary>Solo lo usa el administrador general.</summary>
    public Guid? EmpresaId { get; set; }

    public List<Guid> EstablecimientoIds { get; set; } = [];

    public long Version { get; set; }
}

/// <summary>Cuerpo para que un usuario cambie su propia contraseña.</summary>
public sealed class CambiarContrasenaDto
{
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
    public string Contrasena { get; set; } = string.Empty;
}
