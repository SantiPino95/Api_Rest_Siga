using ApiSiga.Contracts;
using ApiSiga.Contracts.Tareas;

namespace ApiSiga.Core.Servicios;

/// <summary>
/// Gestión del ciclo de vida de las tareas:
/// crear → asignar → realizar → verificar (o anular antes de verificar).
/// </summary>
public interface IServicioTareas
{
    Task<IReadOnlyList<TareaDto>> ListarAsync(
        Guid? empresaId = null,
        Guid? campanaId = null,
        Guid? potreroId = null,
        EstadoTarea? estado = null,
        Guid? ejecutorId = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        bool incluirAnuladas = false,
        CancellationToken cancellationToken = default);

    Task<TareaDto> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Crea una tarea en estado Planificada.</summary>
    Task<TareaDto> CrearAsync(CrearTareaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Modifica una tarea todavía no ejecutada.</summary>
    Task<TareaDto> ActualizarAsync(Guid id, ActualizarTareaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Asigna la tarea a un usuario o a un contratista (pasa a Asignada).</summary>
    Task<TareaDto> AsignarAsync(Guid id, AsignarTareaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Registra la realización de la tarea con sus recursos (pasa a Realizada).</summary>
    Task<TareaDto> RealizarAsync(Guid id, RealizarTareaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Verifica una tarea realizada (pasa a Verificada).</summary>
    Task<TareaDto> VerificarAsync(Guid id, VerificarTareaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Anula una tarea que todavía no fue verificada.</summary>
    Task<TareaDto> AnularAsync(Guid id, AnularTareaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Desactiva/elimina lógicamente una tarea indicando el motivo.</summary>
    Task DesactivarAsync(Guid id, string? motivo, CancellationToken cancellationToken = default);
}
