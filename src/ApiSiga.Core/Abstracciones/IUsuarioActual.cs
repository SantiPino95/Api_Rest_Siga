using ApiSiga.Contracts.Seguridad;

namespace ApiSiga.Core.Abstracciones;

/// <summary>
/// Datos del usuario autenticado que llegan desde el token JWT.
/// Nunca se toman del cuerpo de la petición.
/// </summary>
public interface IUsuarioActual
{
    /// <summary>Indica si la petición trae un usuario autenticado válido.</summary>
    bool EstaAutenticado { get; }

    /// <summary>Id del usuario del token.</summary>
    Guid? UsuarioId { get; }

    /// <summary>Id de la sesión (claim jti) del token.</summary>
    Guid? SesionId { get; }

    /// <summary>Nombre del usuario del token.</summary>
    string? Nombre { get; }

    /// <summary>Correo del usuario del token.</summary>
    string? Email { get; }

    /// <summary>Rol del usuario del token.</summary>
    RolUsuario? Rol { get; }

    /// <summary>Empresa del usuario; null para el administrador general.</summary>
    Guid? EmpresaId { get; }

    /// <summary>Establecimientos permitidos al usuario.</summary>
    IReadOnlyCollection<Guid> EstablecimientoIds { get; }
}

/// <summary>Implementación neutra para diseño, migraciones y trabajos en segundo plano.</summary>
public sealed class UsuarioActualNulo : IUsuarioActual
{
    /// <summary>Instancia única reutilizable del usuario vacío.</summary>
    public static readonly UsuarioActualNulo Instancia = new();

    public bool EstaAutenticado => false;
    public Guid? UsuarioId => null;
    public Guid? SesionId => null;
    public string? Nombre => null;
    public string? Email => null;
    public RolUsuario? Rol => null;
    public Guid? EmpresaId => null;
    public IReadOnlyCollection<Guid> EstablecimientoIds => Array.Empty<Guid>();
}
