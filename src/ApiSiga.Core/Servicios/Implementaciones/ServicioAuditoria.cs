using ApiSiga.Contracts.Auditoria;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Consulta de la bitácora de auditoría con paginación y filtros.
/// </summary>
public sealed class ServicioAuditoria : IServicioAuditoria
{
    private readonly IRepositorioAuditoria _auditoria;
    private readonly IUsuarioActual _usuario;

    public ServicioAuditoria(
        IRepositorioAuditoria auditoria,
        IUsuarioActual usuario)
    {
        _auditoria = auditoria;
        _usuario = usuario;
    }

    /// <summary>
    /// Devuelve una página de auditoría. Valida los límites de paginación y
    /// respeta la empresa del usuario.
    /// </summary>
    public async Task<AuditoriaPaginadaDto> ListarAsync(
        Guid? empresaId = null,
        string? entidad = null,
        string? actor = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        int pagina = 1,
        int tamanoPagina = 50,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Auditoria);

        if (pagina < 1)
        {
            throw new ErrorDeValidacion("La página debe ser mayor o igual que 1.");
        }

        // Se limita el tamaño de página para no devolver respuestas enormes.
        if (tamanoPagina is < 1 or > 200)
        {
            throw new ErrorDeValidacion("El tamaño de página debe estar entre 1 y 200.");
        }

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);

        var (items, total) = await _auditoria.ListarAsync(
            filtro, entidad, actor, desde, hasta, pagina, tamanoPagina, cancellationToken);

        // Se transforma cada fila en el DTO que consume la web.
        var registros = items.Select(item => new AuditoriaDto(
            item.Auditoria.Id,
            item.Auditoria.EmpresaId,
            item.Auditoria.UsuarioId,
            item.ActorNombre,
            item.ActorEmail,
            item.Auditoria.FechaHoraUtc,
            item.Auditoria.Entidad,
            item.Auditoria.EntidadId,
            item.Auditoria.Accion,
            item.Auditoria.DatosAnteriores,
            item.Auditoria.DatosNuevos)).ToList();

        return new AuditoriaPaginadaDto(registros, pagina, tamanoPagina, total);
    }
}
