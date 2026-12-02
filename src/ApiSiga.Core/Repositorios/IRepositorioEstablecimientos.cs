using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de establecimientos.</summary>
public interface IRepositorioEstablecimientos
{
    /// <summary>Lista establecimientos, opcionalmente incluyendo los inactivos.</summary>
    Task<IReadOnlyList<Establecimiento>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un establecimiento por id; puede cargar también su empresa.</summary>
    Task<Establecimiento?> ObtenerPorIdAsync(
        Guid id,
        bool incluirEmpresa = false,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un establecimiento con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>De la lista de ids, devuelve solo los que existen, están activos y son de la empresa.</summary>
    Task<IReadOnlyList<Guid>> FiltrarActivosDeEmpresaAsync(
        IReadOnlyCollection<Guid> ids,
        Guid empresaId,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un establecimiento nuevo para insertar.</summary>
    void Agregar(Establecimiento establecimiento);
}
