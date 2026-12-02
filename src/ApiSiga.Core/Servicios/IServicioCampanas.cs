using ApiSiga.Contracts.Campanas;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de campañas y del cierre de cada potrero dentro de la campaña.</summary>
public interface IServicioCampanas
{
    /// <summary>Lista campañas, opcionalmente incluyendo las anuladas.</summary>
    Task<IReadOnlyList<CampanaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirAnuladas = false,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene una campaña por id.</summary>
    Task<CampanaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Crea una campaña con sus potreros, validando solapamientos.</summary>
    Task<CampanaDto> CrearAsync(
        CrearCampanaDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Actualiza una campaña respetando la versión (concurrencia).</summary>
    Task<CampanaDto> ActualizarAsync(
        Guid id,
        ActualizarCampanaDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Cierra un potrero concreto dentro de la campaña.</summary>
    Task<CampanaPotreroDto> CerrarPotreroAsync(
        Guid id,
        Guid campanaPotreroId,
        CerrarCampanaPotreroDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Anula la campaña (baja lógica).</summary>
    Task AnularAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
