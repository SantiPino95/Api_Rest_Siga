using ApiSiga.Contracts;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Acceso a eventos. Carga el potrero, el tipo, el usuario y las fotos para que
/// el servicio pueda armar la respuesta completa.
/// </summary>
public sealed class RepositorioEventos : IRepositorioEventos
{
    private readonly SigaDbContext _db;

    public RepositorioEventos(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Evento>> ListarAsync(
        Guid? empresaId,
        Guid? campanaId,
        Guid? potreroId,
        Guid? tipoEventoId,
        DateTime? desde,
        DateTime? hasta,
        bool incluirAnulados,
        IReadOnlyCollection<Guid>? establecimientosPermitidos = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Eventos
            .AsNoTracking()
            .Include(e => e.CampanaPotrero)
                .ThenInclude(cp => cp.Potrero)
            .Include(e => e.TipoEvento)
            .Include(e => e.Usuario)
            .Include(e => e.Fotografias)
            .AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(e => e.EmpresaId == idEmpresa);
        }

        if (campanaId is { } idCampana)
        {
            consulta = consulta.Where(e => e.CampanaPotrero.CampanaId == idCampana);
        }

        if (potreroId is { } idPotrero)
        {
            consulta = consulta.Where(e => e.CampanaPotrero.PotreroId == idPotrero);
        }

        if (tipoEventoId is { } idTipo)
        {
            consulta = consulta.Where(e => e.TipoEventoId == idTipo);
        }

        if (desde is { } fechaDesde)
        {
            consulta = consulta.Where(e => e.Fecha >= fechaDesde);
        }

        if (hasta is { } fechaHasta)
        {
            consulta = consulta.Where(e => e.Fecha <= fechaHasta);
        }

        if (!incluirAnulados)
        {
            consulta = consulta.Where(e => e.Estado != EstadoEvento.Anulado);
        }

        if (establecimientosPermitidos is not null)
        {
            consulta = consulta.Where(e =>
                establecimientosPermitidos.Contains(e.CampanaPotrero.Potrero.EstablecimientoId));
        }

        return await consulta
            .OrderByDescending(e => e.Fecha)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Evento?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Eventos
            .Include(e => e.CampanaPotrero)
                .ThenInclude(cp => cp.Potrero)
            .Include(e => e.CampanaPotrero)
                .ThenInclude(cp => cp.Campana)
            .Include(e => e.TipoEvento)
            .Include(e => e.Usuario)
            .Include(e => e.Fotografias)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public void Agregar(Evento evento) => _db.Eventos.Add(evento);
}

/// <summary>Acceso a las fotografías de los eventos.</summary>
public sealed class RepositorioFotografias : IRepositorioFotografias
{
    private readonly SigaDbContext _db;

    public RepositorioFotografias(SigaDbContext db)
    {
        _db = db;
    }

    public Task<Fotografia?> ObtenerAsync(
        Guid eventoId,
        Guid fotografiaId,
        CancellationToken cancellationToken = default) =>
        _db.Fotografias.FirstOrDefaultAsync(
            f => f.EventoId == eventoId && f.Id == fotografiaId,
            cancellationToken);

    public void Agregar(Fotografia fotografia) => _db.Fotografias.Add(fotografia);
}
