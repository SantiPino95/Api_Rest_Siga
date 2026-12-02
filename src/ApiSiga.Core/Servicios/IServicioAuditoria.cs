using ApiSiga.Contracts.Auditoria;

namespace ApiSiga.Core.Servicios;

/// <summary>Consultas de la bitácora de auditoría.</summary>
public interface IServicioAuditoria
{
    /// <summary>Devuelve una página de registros de auditoría según los filtros indicados.</summary>
    Task<AuditoriaPaginadaDto> ListarAsync(
        Guid? empresaId = null,
        string? entidad = null,
        string? actor = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        int pagina = 1,
        int tamanoPagina = 50,
        CancellationToken cancellationToken = default);
}
