// ============================================================================
// DTOs de tareas. Una tarea es un trabajo a realizar en un potrero de campaña,
// con un ciclo de vida: Planificada → Asignada → Realizada → Verificada
// (puede anularse mientras no esté verificada).
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Tareas;

/// <summary>Indica si un recurso usado por la tarea es un insumo o maquinaria.</summary>
public enum TipoRecursoTarea
{
    Insumo,
    Maquinaria
}

/// <summary>Recurso consumido por una tarea, con su cantidad y costo calculado.</summary>
public sealed record TareaRecursoDto(
    TipoRecursoTarea Tipo,
    Guid RecursoId,
    string Nombre,
    decimal Cantidad,
    decimal? CostoUnitario,
    decimal? CostoTotal);

/// <summary>Tarea completa tal como se devuelve al cliente.</summary>
public sealed record TareaDto(
    Guid Id,
    Guid EmpresaId,
    Guid CampanaPotreroId,
    string PotreroNombre,
    Guid? EventoId,
    Guid TipoTareaId,
    string TipoTareaNombre,
    string? Descripcion,
    DateTime? FechaPlanificada,
    DateTime? FechaRealizacion,
    string? Resultado,
    DateTime? FechaComprobacion,
    bool? SolucionoProblema,
    Guid? EjecutorId,
    string? EjecutorNombre,
    string? EjecutorTipo,
    string? AsignadaPor,
    string? VerificadaPor,
    EstadoTarea Estado,
    string? MotivoAnulacion,
    decimal? Costo,
    IReadOnlyList<TareaRecursoDto> Recursos,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear una tarea (queda en estado Planificada).</summary>
public sealed class CrearTareaDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El potrero de campaña es obligatorio.")]
    public Guid CampanaPotreroId { get; set; }

    public Guid? EventoId { get; set; }

    [Required(ErrorMessage = "El tipo de tarea es obligatorio.")]
    public Guid TipoTareaId { get; set; }

    [StringLength(2000, ErrorMessage = "La descripción no puede superar 2000 caracteres.")]
    public string? Descripcion { get; set; }

    public DateTime? FechaPlanificada { get; set; }
}

/// <summary>Cuerpo para modificar una tarea todavía no ejecutada.</summary>
public sealed class ActualizarTareaDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El tipo de tarea es obligatorio.")]
    public Guid TipoTareaId { get; set; }

    [StringLength(2000, ErrorMessage = "La descripción no puede superar 2000 caracteres.")]
    public string? Descripcion { get; set; }

    public DateTime? FechaPlanificada { get; set; }
    public long Version { get; set; }
}

/// <summary>
/// Cuerpo para asignar la tarea. Se indica un usuario O un contratista, nunca
/// los dos a la vez.
/// </summary>
public sealed class AsignarTareaDto
{
    public Guid? AsignadaAUsuarioId { get; set; }
    public Guid? AsignadaAContratistaId { get; set; }
    public DateTime? FechaPlanificada { get; set; }
    public long Version { get; set; }
}

/// <summary>Recurso concreto consumido al realizar la tarea.</summary>
public sealed class RecursoUtilizadoDto
{
    public TipoRecursoTarea Tipo { get; set; }
    public Guid RecursoId { get; set; }

    /// <summary>Cantidad de unidades para insumos y horas para maquinaria.</summary>
    [Range(0.0001, 999999999, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Cantidad { get; set; }
}

/// <summary>Cuerpo con el que el ejecutor informa que realizó la tarea.</summary>
public sealed class RealizarTareaDto
{
    [Required(ErrorMessage = "El resultado es obligatorio.")]
    [StringLength(2000, ErrorMessage = "El resultado no puede superar 2000 caracteres.")]
    public string Resultado { get; set; } = string.Empty;

    public DateTime? FechaRealizacion { get; set; }
    public bool? SolucionoProblema { get; set; }
    public List<RecursoUtilizadoDto> Recursos { get; set; } = [];
    public long Version { get; set; }
}

/// <summary>Cuerpo con el que un responsable verifica una tarea realizada.</summary>
public sealed class VerificarTareaDto
{
    public bool SolucionoProblema { get; set; }
    public DateTime? FechaComprobacion { get; set; }
    public long Version { get; set; }
}

/// <summary>Cuerpo para anular una tarea que aún no fue verificada.</summary>
public sealed class AnularTareaDto
{
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(500, ErrorMessage = "El motivo no puede superar 500 caracteres.")]
    public string MotivoAnulacion { get; set; } = string.Empty;

    public long Version { get; set; }
}
