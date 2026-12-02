using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>
/// Acceso a datos de empresas. La implementación vive en Infrastructure.
/// </summary>
public interface IRepositorioEmpresas
{
    /// <summary>Lista empresas, opcionalmente incluyendo las inactivas.</summary>
    Task<IReadOnlyList<Empresa>> ListarAsync(
        bool incluirInactivas,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene una empresa por su id.</summary>
    Task<Empresa?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe una empresa con ese nombre.</summary>
    Task<bool> ExisteNombreAsync(
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca una empresa nueva para insertar.</summary>
    void Agregar(Empresa empresa);
}
