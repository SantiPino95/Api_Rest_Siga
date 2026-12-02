using ApiSiga.Contracts.Cultivos;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de cultivos de una empresa.</summary>
public interface IServicioCultivos
{
    Task<IReadOnlyList<CultivoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<CultivoDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CultivoDto> CrearAsync(
        CrearCultivoDto dto,
        CancellationToken cancellationToken = default);

    Task<CultivoDto> ActualizarAsync(
        Guid id,
        ActualizarCultivoDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Desactiva un cultivo (baja lógica).</summary>
    Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
