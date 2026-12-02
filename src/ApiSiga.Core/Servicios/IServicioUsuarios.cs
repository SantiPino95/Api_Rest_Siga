using ApiSiga.Contracts.Usuarios;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de usuarios y sus establecimientos asignados.</summary>
public interface IServicioUsuarios
{
    Task<IReadOnlyList<UsuarioDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<UsuarioDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<UsuarioDto> CrearAsync(
        CrearUsuarioDto dto,
        CancellationToken cancellationToken = default);

    Task<UsuarioDto> ActualizarAsync(
        Guid id,
        ActualizarUsuarioDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Desactiva un usuario (baja lógica).</summary>
    Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Cambia la contraseña de un usuario.</summary>
    Task<UsuarioDto> CambiarContrasenaAsync(
        Guid id,
        CambiarContrasenaDto dto,
        CancellationToken cancellationToken = default);
}
