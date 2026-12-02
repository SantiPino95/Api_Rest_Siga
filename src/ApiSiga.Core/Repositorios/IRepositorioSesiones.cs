using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Registro de la sesión activa de cada usuario.</summary>
public interface IRepositorioSesiones
{
    /// <summary>Obtiene la sesión actual de un usuario, si tiene una.</summary>
    Task<SesionUsuario?> ObtenerPorUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Indica si el token sigue siendo la sesión vigente del usuario y no expiró.
    /// </summary>
    Task<bool> EsValidaAsync(
        Guid usuarioId,
        Guid tokenId,
        DateTime ahoraUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Marca una sesión nueva para insertar.</summary>
    void Agregar(SesionUsuario sesion);

    /// <summary>Marca una sesión para eliminar (cierre de sesión).</summary>
    void Eliminar(SesionUsuario sesion);
}
