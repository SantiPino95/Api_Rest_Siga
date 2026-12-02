using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de cultivos.</summary>
public interface IRepositorioCultivos
{
    /// <summary>Lista cultivos, opcionalmente incluyendo los inactivos.</summary>
    Task<IReadOnlyList<Cultivo>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un cultivo por id.</summary>
    Task<Cultivo?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un cultivo con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un cultivo nuevo para insertar.</summary>
    void Agregar(Cultivo cultivo);
}
