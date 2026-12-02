using ApiSiga.Contracts.Auth;

namespace ApiSiga.Core.Servicios;

/// <summary>Inicio de sesión, consulta de la sesión actual y cierre de sesión.</summary>
public interface IServicioAutenticacion
{
    /// <summary>Valida credenciales, controla la sesión única y emite el token JWT.</summary>
    Task<RespuestaInicioSesionDto> IniciarSesionAsync(
        IniciarSesionDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Devuelve el perfil del usuario autenticado en la petición actual.</summary>
    Task<UsuarioSesionDto> ObtenerSesionActualAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Cierra la sesión asociada al token de la petición actual.</summary>
    Task CerrarSesionAsync(CancellationToken cancellationToken = default);
}
