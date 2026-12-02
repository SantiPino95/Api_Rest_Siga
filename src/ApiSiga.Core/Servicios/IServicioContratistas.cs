using ApiSiga.Contracts.Contratistas;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de contratistas de una empresa.</summary>
public interface IServicioContratistas
{
    Task<IReadOnlyList<ContratistaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<ContratistaDto> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ContratistaDto> CrearAsync(CrearContratistaDto dto, CancellationToken cancellationToken = default);
    Task<ContratistaDto> ActualizarAsync(Guid id, ActualizarContratistaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Desactiva un contratista (baja lógica).</summary>
    Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default);
}
