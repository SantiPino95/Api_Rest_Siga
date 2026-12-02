using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso al catálogo de tipos de evento de cada empresa.</summary>
public sealed class RepositorioTiposEvento : IRepositorioTiposEvento
{
    private readonly SigaDbContext _db;

    public RepositorioTiposEvento(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TipoEvento>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.TiposEvento.AsNoTracking().AsQueryable();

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

    public Task<TipoEvento?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.TiposEvento.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.TiposEvento.AnyAsync(
            e => e.EmpresaId == empresaId
                 && e.Nombre == nombre
                 && (excluirId == null || e.Id != excluirId),
            cancellationToken);

    public void Agregar(TipoEvento tipoEvento) => _db.TiposEvento.Add(tipoEvento);
}

/// <summary>Acceso al catálogo de tipos de tarea de cada empresa.</summary>
public sealed class RepositorioTiposTarea : IRepositorioTiposTarea
{
    private readonly SigaDbContext _db;

    public RepositorioTiposTarea(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TipoTarea>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.TiposTarea.AsNoTracking().AsQueryable();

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

    public Task<TipoTarea?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.TiposTarea.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.TiposTarea.AnyAsync(
            e => e.EmpresaId == empresaId
                 && e.Nombre == nombre
                 && (excluirId == null || e.Id != excluirId),
            cancellationToken);

    public void Agregar(TipoTarea tipoTarea) => _db.TiposTarea.Add(tipoTarea);
}
