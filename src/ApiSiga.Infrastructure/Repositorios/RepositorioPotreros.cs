using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso a los potreros de cada establecimiento.</summary>
public sealed class RepositorioPotreros : IRepositorioPotreros
{
    private readonly SigaDbContext _db;

    public RepositorioPotreros(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Potrero>> ListarAsync(
        Guid? empresaId,
        Guid? establecimientoId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Potreros
            .AsNoTracking()
            .Include(p => p.Establecimiento)
            .AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(p => p.EmpresaId == idEmpresa);
        }

        if (establecimientoId is { } idEstablecimiento)
        {
            consulta = consulta.Where(p => p.EstablecimientoId == idEstablecimiento);
        }

        if (!incluirInactivos)
        {
            consulta = consulta.Where(p => p.Activo);
        }

        return await consulta
            .OrderBy(p => p.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<Potrero?> ObtenerPorIdAsync(
        Guid id,
        bool incluirEstablecimiento = false,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Potreros.AsQueryable();

        if (incluirEstablecimiento)
        {
            consulta = consulta.Include(p => p.Establecimiento);
        }

        return await consulta.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Potrero>> ObtenerPorIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await _db.Potreros
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExisteNombreAsync(
        Guid establecimientoId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Potreros.AnyAsync(
            p => p.EstablecimientoId == establecimientoId
                 && p.Nombre == nombre
                 && (excluirId == null || p.Id != excluirId),
            cancellationToken);

    public void Agregar(Potrero potrero) => _db.Potreros.Add(potrero);
}
