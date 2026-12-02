using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de tipos de evento.</summary>
public interface IRepositorioTiposEvento
{
    /// <summary>Lista tipos de evento, opcionalmente incluyendo los inactivos.</summary>
    Task<IReadOnlyList<TipoEvento>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un tipo de evento por id.</summary>
    Task<TipoEvento?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un tipo de evento con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un tipo de evento nuevo para insertar.</summary>
    void Agregar(TipoEvento tipoEvento);
}
