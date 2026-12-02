using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de potreros.</summary>
public interface IRepositorioPotreros
{
    /// <summary>Lista potreros filtrando por empresa y/o establecimiento.</summary>
    Task<IReadOnlyList<Potrero>> ListarAsync(
        Guid? empresaId,
        Guid? establecimientoId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un potrero por id; puede cargar también su establecimiento.</summary>
    Task<Potrero?> ObtenerPorIdAsync(
        Guid id,
        bool incluirEstablecimiento = false,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene varios potreros por sus ids.</summary>
    Task<IReadOnlyList<Potrero>> ObtenerPorIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un potrero con ese nombre en el establecimiento.</summary>
    Task<bool> ExisteNombreAsync(
        Guid establecimientoId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un potrero nuevo para insertar.</summary>
    void Agregar(Potrero potrero);
}
