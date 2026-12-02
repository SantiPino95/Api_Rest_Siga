using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de tipos de tarea.</summary>
public interface IRepositorioTiposTarea
{
    /// <summary>Lista tipos de tarea, opcionalmente incluyendo los inactivos.</summary>
    Task<IReadOnlyList<TipoTarea>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un tipo de tarea por id.</summary>
    Task<TipoTarea?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un tipo de tarea con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un tipo de tarea nuevo para insertar.</summary>
    void Agregar(TipoTarea tipoTarea);
}
