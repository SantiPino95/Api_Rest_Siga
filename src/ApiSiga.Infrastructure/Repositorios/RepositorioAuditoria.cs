using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Lectura de la bitácora de auditoría con filtros y paginación. Solo consulta,
/// no modifica datos.
/// </summary>
public sealed class RepositorioAuditoria : IRepositorioAuditoria
{
    private readonly SigaDbContext _db;

    public RepositorioAuditoria(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<AuditoriaRegistro> Items, int Total)> ListarAsync(
        Guid? empresaId,
        string? entidad,
        string? actor,
        DateTime? desde,
        DateTime? hasta,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Auditorias.AsNoTracking().AsQueryable();

        // Filtros opcionales: empresa, entidad, actor (nombre o correo) y fechas.
        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(a => a.EmpresaId == idEmpresa);
        }

        if (!string.IsNullOrWhiteSpace(entidad))
        {
            var patron = entidad.Trim();
            consulta = consulta.Where(a => a.Entidad.Contains(patron));
        }

        if (!string.IsNullOrWhiteSpace(actor))
        {
            var patron = actor.Trim();
            var idsUsuario = _db.Usuarios
                .Where(u => u.Nombre.Contains(patron) || u.Email.Contains(patron))
                .Select(u => u.Id);

            consulta = consulta.Where(a => a.UsuarioId != null && idsUsuario.Contains(a.UsuarioId.Value));
        }

        if (desde is { } fechaDesde)
        {
            consulta = consulta.Where(a => a.FechaHoraUtc >= fechaDesde);
        }

        if (hasta is { } fechaHasta)
        {
            consulta = consulta.Where(a => a.FechaHoraUtc <= fechaHasta);
        }

        var total = await consulta.CountAsync(cancellationToken);

        // Se pagina y se traen el nombre y el correo del actor de cada fila.
        var items = await consulta
            .OrderByDescending(a => a.FechaHoraUtc)
            .ThenByDescending(a => a.Id)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(a => new AuditoriaRegistro(
                a,
                _db.Usuarios
                    .Where(u => u.Id == a.UsuarioId)
                    .Select(u => u.Nombre)
                    .FirstOrDefault(),
                _db.Usuarios
                    .Where(u => u.Id == a.UsuarioId)
                    .Select(u => u.Email)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
