using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de eventos de campo.</summary>
public interface IRepositorioEventos
{
    /// <summary>
    /// Lista eventos aplicando los filtros indicados. Si se pasan
    /// <paramref name="establecimientosPermitidos"/>, solo devuelve los de esos establecimientos.
    /// </summary>
    Task<IReadOnlyList<Evento>> ListarAsync(
        Guid? empresaId,
        Guid? campanaId,
        Guid? potreroId,
        Guid? tipoEventoId,
        DateTime? desde,
        DateTime? hasta,
        bool incluirAnulados,
        IReadOnlyCollection<Guid>? establecimientosPermitidos = null,
        CancellationToken cancellationToken = default);

    /// <summary>Obtiene un evento por id, con sus fotos y relaciones.</summary>
    Task<Evento?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un evento nuevo para insertar.</summary>
    void Agregar(Evento evento);
}
