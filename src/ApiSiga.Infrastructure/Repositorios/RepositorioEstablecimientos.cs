using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso a los establecimientos y a la validación de sus permisos.</summary>
public sealed class RepositorioEstablecimientos : IRepositorioEstablecimientos
{
    private readonly SigaDbContext _db;

    public RepositorioEstablecimientos(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Establecimiento>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Establecimientos
            .AsNoTracking()
            .Include(e => e.Empresa)
            .AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(e => e.EmpresaId == idEmpresa);
        }

        if (!incluirInactivos)
        {
            consulta = consulta.Where(e => e.Activo);
        }

        return await consulta
            .OrderBy(e => e.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<Establecimiento?> ObtenerPorIdAsync(
        Guid id,
        bool incluirEmpresa = false,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Establecimientos.AsQueryable();

        if (incluirEmpresa)
        {
            consulta = consulta.Include(e => e.Empresa);
        }

        return await consulta.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Establecimientos.AnyAsync(
            e => e.EmpresaId == empresaId
                 && e.Nombre == nombre
                 && (excluirId == null || e.Id != excluirId),
            cancellationToken);

    public async Task<IReadOnlyList<Guid>> FiltrarActivosDeEmpresaAsync(
        IReadOnlyCollection<Guid> ids,
        Guid empresaId,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await _db.Establecimientos
            .AsNoTracking()
            .Where(e => ids.Contains(e.Id) && e.EmpresaId == empresaId && e.Activo)
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    public void Agregar(Establecimiento establecimiento) =>
        _db.Establecimientos.Add(establecimiento);
}
