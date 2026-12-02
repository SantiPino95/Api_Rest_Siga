using ApiSiga.Contracts;
using ApiSiga.Contracts.Reportes;

namespace ApiSiga.Core.Servicios;

/// <summary>Reportes de solo lectura: actividad, costos y estado de tareas.</summary>
public interface IServicioReportes
{
    /// <summary>Resumen de eventos y tareas en un rango de fechas.</summary>
    Task<ActividadReporteDto> ActividadAsync(
        Guid? empresaId = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        CancellationToken cancellationToken = default);

    /// <summary>Costos de insumos y maquinaria, opcionalmente por campaña.</summary>
    Task<CostosReporteDto> CostosAsync(
        Guid? empresaId = null,
        Guid? campanaId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Conteo de tareas por estado, tipo y potrero.</summary>
    Task<TareasReporteDto> TareasAsync(
        Guid? empresaId = null,
        EstadoTarea? estado = null,
        CancellationToken cancellationToken = default);
}
