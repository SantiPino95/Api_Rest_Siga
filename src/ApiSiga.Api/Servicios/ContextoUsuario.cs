using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Api.Servicios;

/// <summary>Lee la identidad del token JWT de la petición actual.</summary>
public sealed class ContextoUsuario : IUsuarioActual
{
    private readonly IHttpContextAccessor _acceso;

    public ContextoUsuario(IHttpContextAccessor acceso)
    {
        _acceso = acceso;
    }

    private ClaimsPrincipal? Principal => _acceso.HttpContext?.User;

    /// <summary>Indica si la petición trae un token válido.</summary>
    public bool EstaAutenticado => Principal?.Identity?.IsAuthenticated ?? false;

    /// <summary>Id del usuario autenticado.</summary>
    public Guid? UsuarioId =>
        LeerGuid(ClaimTypes.NameIdentifier) ?? LeerGuid("sub");

    /// <summary>Id de la sesión (claim jti), usado para la sesión única.</summary>
    public Guid? SesionId => LeerGuid(JwtRegisteredClaimNames.Jti);

    /// <summary>Nombre visible del usuario.</summary>
    public string? Nombre => Principal?.FindFirstValue(ClaimTypes.Name);

    /// <summary>Correo del usuario.</summary>
    public string? Email =>
        Principal?.FindFirstValue(ClaimTypes.Email) ?? Principal?.FindFirstValue("email");

    /// <summary>Rol del usuario, leído del claim de rol.</summary>
    public RolUsuario? Rol =>
        Enum.TryParse<RolUsuario>(Principal?.FindFirstValue(ClaimTypes.Role), out var rol) ? rol : null;

    /// <summary>Empresa del usuario; nula si es administrador general.</summary>
    public Guid? EmpresaId => LeerGuid("empresa_id");

    /// <summary>Establecimientos a los que el usuario tiene acceso.</summary>
    public IReadOnlyCollection<Guid> EstablecimientoIds =>
        Principal?.FindAll("establecimiento_id")
            .Select(c => Guid.TryParse(c.Value, out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .ToList() ?? [];

    /// <summary>Lee un claim como Guid; devuelve null si falta o no es válido.</summary>
    private Guid? LeerGuid(string tipo)
    {
        var valor = Principal?.FindFirstValue(tipo);
        return Guid.TryParse(valor, out var id) ? id : null;
    }
}
