using ApiSiga.Contracts;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Acceso a campañas y a sus potreros asignados. Incluye la consulta que
/// detecta potreros ocupados en un rango de fechas.
/// </summary>
public sealed class RepositorioCampanas : IRepositorioCampanas
{
    private readonly SigaDbContext _db;

    public RepositorioCampanas(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Campana>> ListarAsync(
        Guid? empresaId,
        bool incluirAnuladas,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Campanas
            .AsNoTracking()
            .Include(c => c.Cultivo)
            .Include(c => c.CampanaPotreros)
                .ThenInclude(cp => cp.Potrero)
            .AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(c => c.EmpresaId == idEmpresa);
        }

        if (!incluirAnuladas)
        {
            consulta = consulta.Where(c => c.Estado != EstadoCampana.Anulada);
        }

        return await consulta
            .OrderByDescending(c => c.FechaInicio)
            .ThenBy(c => c.Nombre)
            .ToListAsync(cancellationToken);
    }

    public Task<Campana?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Campanas
            .Include(c => c.Cultivo)
            .Include(c => c.CampanaPotreros)
                .ThenInclude(cp => cp.Potrero)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<CampanaPotrero?> ObtenerPotreroPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.CampanaPotreros
            .Include(cp => cp.Campana)
            .Include(cp => cp.Potrero)
            .FirstOrDefaultAsync(cp => cp.Id == id, cancellationToken);

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Campanas.AnyAsync(
            c => c.EmpresaId == empresaId
                 && c.Nombre == nombre
                 && (excluirId == null || c.Id != excluirId),
            cancellationToken);

    public async Task<IReadOnlyList<Guid>> BuscarPotrerosSolapadosAsync(
        IReadOnlyCollection<Guid> potreroIds,
        DateTime inicio,
        DateTime? fin,
        Guid? campanaExcluida = null,
        CancellationToken cancellationToken = default)
    {
        if (potreroIds.Count == 0)
        {
            return [];
        }

        var consulta = _db.CampanaPotreros
            .AsNoTracking()
            .Where(cp => potreroIds.Contains(cp.PotreroId)
                         && cp.Estado != EstadoCampana.Anulada
                         && cp.Campana.Estado != EstadoCampana.Anulada);

        if (campanaExcluida is { } excluir)
        {
            consulta = consulta.Where(cp => cp.CampanaId != excluir);
        }

        // Dos rangos se solapan si el inicio de uno no supera el fin del otro.
        // Un fin nulo significa "abierto": solo lo limita el inicio del otro rango.
        if (fin is { } fechaFin)
        {
            consulta = consulta.Where(cp => cp.FechaInicio <= fechaFin);
        }

        consulta = consulta.Where(cp => cp.FechaFin == null || cp.FechaFin >= inicio);

        return await consulta
            .Select(cp => cp.PotreroId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public void Agregar(Campana campana) => _db.Campanas.Add(campana);

    public void AgregarPotrero(CampanaPotrero asignacion) =>
        _db.CampanaPotreros.Add(asignacion);
}
