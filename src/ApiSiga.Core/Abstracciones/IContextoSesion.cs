namespace ApiSiga.Core.Abstracciones;

/// <summary>
/// Datos del transporte de la petición de login, sin depender de ASP.NET Core en Core.
/// </summary>
public interface IContextoSesion
{
    string? DireccionIp { get; }
    string? AgenteUsuario { get; }
}
