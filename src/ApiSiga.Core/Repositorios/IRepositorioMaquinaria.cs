using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de maquinaria.</summary>
public interface IRepositorioMaquinaria
{
    /// <summary>Lista máquinas, opcionalmente incluyendo las inactivas.</summary>
    Task<IReadOnlyList<Maquinaria>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivas,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene una máquina por id.</summary>
    Task<Maquinaria?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe una máquina con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca una máquina nueva para insertar.</summary>
    void Agregar(Maquinaria maquinaria);
}
