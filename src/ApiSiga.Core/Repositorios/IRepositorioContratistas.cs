using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de contratistas de una empresa.</summary>
public interface IRepositorioContratistas
{
    /// <summary>Lista contratistas, opcionalmente incluyendo los inactivos.</summary>
    Task<IReadOnlyList<Contratista>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un contratista por su id.</summary>
    Task<Contratista?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene el contratista vinculado a una cuenta de usuario, si existe.</summary>
    Task<Contratista?> ObtenerPorUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    /// <summary>Busca un contratista por nombre dentro de una empresa.</summary>
    Task<Contratista?> ObtenerPorNombreAsync(
        Guid empresaId,
        string nombre,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un contratista con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un contratista nuevo para insertar.</summary>
    void Agregar(Contratista contratista);
}
