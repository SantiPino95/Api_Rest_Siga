using ApiSiga.Contracts;
using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de tareas y de los recursos que consumen.</summary>
public interface IRepositorioTareas
{
    /// <summary>
    /// Lista tareas aplicando filtros por empresa, campaña, potrero, estado,
    /// ejecutor y rango de fechas.
    /// </summary>
    Task<IReadOnlyList<Tarea>> ListarAsync(
        Guid? empresaId,
        Guid? campanaId,
        Guid? potreroId,
        EstadoTarea? estado,
        Guid? ejecutorUsuarioId,
        Guid? ejecutorContratistaId,
        DateTime? desde,
        DateTime? hasta,
        bool incluirAnuladas,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene una tarea por id, con sus recursos y relaciones.</summary>
    Task<Tarea?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Marca una tarea nueva para insertar.</summary>
    void Agregar(Tarea tarea);

    /// <summary>Marca un insumo consumido para insertar.</summary>
    void AgregarInsumo(TareaInsumo insumo);

    /// <summary>Marca una máquina utilizada para insertar.</summary>
    void AgregarMaquinaria(TareaMaquinaria maquinaria);
}
