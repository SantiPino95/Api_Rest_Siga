using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Core.Entidades;

/// <summary>Cuenta que puede iniciar sesión en el sistema.</summary>
public class Usuario : EntidadBase
{
    /// <summary>Nombre completo del usuario.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Correo usado para iniciar sesión; debe ser único.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Contraseña cifrada (hash). Nunca se guarda la contraseña en claro.</summary>
    public string HashContrasena { get; set; } = string.Empty;

    /// <summary>Rol que determina sus permisos.</summary>
    public RolUsuario Rol { get; set; }

    /// <summary>Si está inactivo no puede iniciar sesión.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Empresa principal del usuario. Nula para el administrador general.</summary>
    public Guid? EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    /// <summary>Establecimientos a los que el usuario tiene acceso.</summary>
    public ICollection<UsuarioAlcance> Alcances { get; set; } = [];

    /// <summary>Registros de contratista vinculados a este usuario, si los hay.</summary>
    public ICollection<Contratista> Contratistas { get; set; } = [];
}

/// <summary>
/// Sesión activa de un usuario. Hay como máximo una fila por usuario: el token
/// presentado en cada petición debe coincidir con <see cref="TokenId"/>.
/// </summary>
public class SesionUsuario
{
    /// <summary>Usuario dueño de la sesión (clave primaria).</summary>
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    /// <summary>Valor del claim <c>jti</c> del JWT vigente.</summary>
    public Guid TokenId { get; set; }

    /// <summary>Momento en que se inició la sesión, en UTC.</summary>
    public DateTime IniciadaUtc { get; set; }

    /// <summary>Momento en que expira la sesión, en UTC.</summary>
    public DateTime ExpiraUtc { get; set; }

    /// <summary>IP desde la que se inició sesión (informativo).</summary>
    public string? DireccionIp { get; set; }

    /// <summary>Navegador o app usada al iniciar sesión (informativo).</summary>
    public string? AgenteUsuario { get; set; }
}

/// <summary>
/// Alcance de un usuario: empresa completa o un establecimiento concreto.
/// </summary>
public class UsuarioAlcance : EntidadBase
{
    /// <summary>Usuario al que aplica el alcance.</summary>
    public Guid UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    /// <summary>Empresa del alcance.</summary>
    public Guid EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;

    /// <summary>Establecimiento concreto; null significa toda la empresa.</summary>
    public Guid? EstablecimientoId { get; set; }
    public Establecimiento? Establecimiento { get; set; }
}

/// <summary>Contratista de una empresa; puede tener o no cuenta de acceso.</summary>
public class Contratista : EntidadEmpresa
{
    /// <summary>Nombre del contratista o de su empresa.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cuenta de acceso del contratista. Opcional en el MVP.</summary>
    public Guid? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    /// <summary>Si está inactivo no se le pueden asignar tareas.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;

    /// <summary>Tareas asignadas a este contratista.</summary>
    public ICollection<Tarea> TareasAsignadas { get; set; } = [];
}
