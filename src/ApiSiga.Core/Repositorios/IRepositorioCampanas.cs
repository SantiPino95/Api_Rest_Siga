using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>
/// Acceso a datos de campañas y de las asignaciones de potreros a campañas.
/// </summary>
public interface IRepositorioCampanas
{
    /// <summary>Lista las campañas de una empresa (o de todas si empresaId es null).</summary>
    Task<IReadOnlyList<Campana>> ListarAsync(
        Guid? empresaId,
        bool incluirAnuladas,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene una campaña por id, con su cultivo y potreros.</summary>
    Task<Campana?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene una asignación (potrero de campaña) por id.</summary>
    Task<CampanaPotrero?> ObtenerPotreroPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe una campaña con ese nombre en la empresa.</summary>
    Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Devuelve los potreros que ya tienen una campaña no anulada en el rango indicado.
    /// Es la regla que también se revalida cuando el móvil sincroniza sin conexión.
    /// </summary>
    Task<IReadOnlyList<Guid>> BuscarPotrerosSolapadosAsync(
        IReadOnlyCollection<Guid> potreroIds,
        DateTime inicio,
        DateTime? fin,
        Guid? campanaExcluida = null,
        CancellationToken cancellationToken = default);

    /// <summary>Marca una campaña nueva para insertar.</summary>
    void Agregar(Campana campana);

    /// <summary>Marca una asignación potrero-campaña nueva para insertar.</summary>
    void AgregarPotrero(CampanaPotrero asignacion);
}
