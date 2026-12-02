using ApiSiga.Contracts.Establecimientos;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de establecimientos de una empresa.</summary>
public interface IServicioEstablecimientos
{
    Task<IReadOnlyList<EstablecimientoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<EstablecimientoDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<EstablecimientoDto> CrearAsync(
        CrearEstablecimientoDto dto,
        CancellationToken cancellationToken = default);

    Task<EstablecimientoDto> ActualizarAsync(
        Guid id,
        ActualizarEstablecimientoDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Desactiva un establecimiento (baja lógica).</summary>
    Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
