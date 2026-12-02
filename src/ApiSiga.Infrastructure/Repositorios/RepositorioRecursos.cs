using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso al catálogo de insumos de cada empresa.</summary>
public sealed class RepositorioInsumos : IRepositorioInsumos
{
    private readonly SigaDbContext _db;

    public RepositorioInsumos(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Insumo>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Insumos.AsNoTracking().AsQueryable();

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

    public Task<Insumo?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Insumos.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Insumos.AnyAsync(
            e => e.EmpresaId == empresaId
                 && e.Nombre == nombre
                 && (excluirId == null || e.Id != excluirId),
            cancellationToken);

    public void Agregar(Insumo insumo) => _db.Insumos.Add(insumo);
}

/// <summary>Acceso al catálogo de maquinaria de cada empresa.</summary>
public sealed class RepositorioMaquinaria : IRepositorioMaquinaria
{
    private readonly SigaDbContext _db;

    public RepositorioMaquinaria(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Maquinaria>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivas,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Maquinarias.AsNoTracking().AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(e => e.EmpresaId == idEmpresa);
        }

        if (!incluirInactivas)
        {
            consulta = consulta.Where(e => e.Activo);
        }

        return await consulta
            .OrderBy(e => e.Nombre)
            .ToListAsync(cancellationToken);
    }

    public Task<Maquinaria?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Maquinarias.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Maquinarias.AnyAsync(
            e => e.EmpresaId == empresaId
                 && e.Nombre == nombre
                 && (excluirId == null || e.Id != excluirId),
            cancellationToken);

    public void Agregar(Maquinaria maquinaria) => _db.Maquinarias.Add(maquinaria);
}
