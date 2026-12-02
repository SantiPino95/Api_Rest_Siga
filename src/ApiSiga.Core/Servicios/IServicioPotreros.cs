using ApiSiga.Contracts.Potreros;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de potreros de los establecimientos.</summary>
public interface IServicioPotreros
{
    Task<IReadOnlyList<PotreroDto>> ListarAsync(
        Guid? empresaId = null,
        Guid? establecimientoId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<PotreroDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PotreroDto> CrearAsync(
        CrearPotreroDto dto,
        CancellationToken cancellationToken = default);

    Task<PotreroDto> ActualizarAsync(
        Guid id,
        ActualizarPotreroDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Desactiva un potrero (baja lógica).</summary>
    Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
