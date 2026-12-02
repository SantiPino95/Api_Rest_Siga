using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Api.Servicios;

/// <summary>Datos del cliente que se guardan junto a la sesión, por si hay que auditarla.</summary>
public sealed class ContextoSesion : IContextoSesion
{
    private readonly IHttpContextAccessor _acceso;

    public ContextoSesion(IHttpContextAccessor acceso)
    {
        _acceso = acceso;
    }

    public string? DireccionIp =>
        // IP desde la que llega la petición (útil para auditar inicios de sesión).
        _acceso.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? AgenteUsuario =>
        // Navegador o aplicación que hizo la petición.
        _acceso.HttpContext?.Request.Headers.UserAgent.ToString() is { Length: > 0 } agente
            ? agente
            : null;
}
