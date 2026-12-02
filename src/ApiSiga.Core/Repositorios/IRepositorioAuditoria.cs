using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Registro de auditoría con los datos del actor ya resueltos.</summary>
public sealed record AuditoriaRegistro(
    Auditoria Auditoria,
    string? ActorNombre,
    string? ActorEmail);

/// <summary>
/// Acceso a la bitácora de auditoría. Permite filtrar por empresa, entidad,
/// actor y rango de fechas, con paginación.
/// </summary>
public interface IRepositorioAuditoria
{
    /// <summary>Devuelve una página de registros de auditoría y el total de coincidencias.</summary>
    Task<(IReadOnlyList<AuditoriaRegistro> Items, int Total)> ListarAsync(
        Guid? empresaId,
        string? entidad,
        string? actor,
        DateTime? desde,
        DateTime? hasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);
}
