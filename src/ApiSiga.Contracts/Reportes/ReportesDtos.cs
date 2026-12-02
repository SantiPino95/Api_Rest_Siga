// ============================================================================
// DTOs de reportes. Son respuestas de solo lectura que resumen la actividad,
// los costos y el estado de las tareas de una empresa.
// ============================================================================

namespace ApiSiga.Contracts.Reportes;

/// <summary>Par clave/cantidad usado en los agrupamientos de los reportes.</summary>
public sealed record ConteoDto(string Clave, int Cantidad);

/// <summary>Resumen de actividad: eventos y tareas en un rango de fechas.</summary>
public sealed record ActividadReporteDto(
    DateTime? Desde,
    DateTime? Hasta,
    int Eventos,
    int EventosAnulados,
    int Tareas,
    int TareasRealizadas,
    int TareasVerificadas,
    int TareasAnuladas,
    IReadOnlyList<ConteoDto> EventosPorTipo,
    IReadOnlyList<ConteoDto> TareasPorTipo);

/// <summary>Costo acumulado de un tipo de tarea.</summary>
public sealed record CostoPorTipoTareaDto(
    string TipoTarea,
    decimal CostoInsumos,
    decimal CostoMaquinaria,
    decimal CostoTotal);

/// <summary>Reporte de costos, opcionalmente filtrado por campaña.</summary>
public sealed record CostosReporteDto(
    Guid? CampanaId,
    string? CampanaNombre,
    decimal CostoInsumos,
    decimal CostoMaquinaria,
    decimal CostoRegistrado,
    decimal CostoTotal,
    IReadOnlyList<CostoPorTipoTareaDto> PorTipoTarea);

/// <summary>Reporte de tareas agrupadas por estado, tipo y potrero.</summary>
public sealed record TareasReporteDto(
    int Total,
    IReadOnlyList<ConteoDto> PorEstado,
    IReadOnlyList<ConteoDto> PorTipo,
    IReadOnlyList<ConteoDto> PorPotrero);
