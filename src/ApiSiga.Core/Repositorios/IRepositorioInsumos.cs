using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de insumos.</summary>
public interface IRepositorioInsumos
{
    /// <summary>Lista insumos, opcionalmente incluyendo los inactivos.</summary>
    Task<IReadOnlyList<Insumo>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un insumo por id.</summary>
    Task<Insumo?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un insumo con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un insumo nuevo para insertar.</summary>
    void Agregar(Insumo insumo);
}
