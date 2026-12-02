// ============================================================================
// DTOs de autenticación: datos de entrada del login y datos de salida del token.
// ============================================================================

using System.ComponentModel.DataAnnotations;
using ApiSiga.Contracts.Seguridad;

namespace ApiSiga.Contracts.Auth;

/// <summary>
/// Cuerpo del POST /api/v1/auth/login.
/// Las anotaciones [Required] y [EmailAddress] hacen que ASP.NET valide el formato
/// antes de que la petición llegue al servicio.
/// </summary>
public sealed class IniciarSesionDto
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Contrasena { get; set; } = string.Empty;

    /// <summary>
    /// Confirma que se quiere cerrar la sesión activa en otro dispositivo.
    /// Solo tiene efecto si el servidor permite forzar el cierre.
    /// </summary>
    public bool ForzarCierreSesion { get; set; }
}

/// <summary>
/// Perfil de la sesión actual. No incluye la contraseña ni el hash.
/// </summary>
public sealed record UsuarioSesionDto(
    Guid Id,
    string Nombre,
    string Email,
    RolUsuario Rol,
    Guid? EmpresaId,
    string? EmpresaNombre,
    IReadOnlyList<Guid> EstablecimientoIds,
    string EtiquetaAlcance);

/// <summary>
/// Respuesta del login: el token JWT, su fecha de expiración y el perfil del usuario.
/// </summary>
public sealed record RespuestaInicioSesionDto(
    string Token,
    DateTime Expira,
    UsuarioSesionDto Usuario);
