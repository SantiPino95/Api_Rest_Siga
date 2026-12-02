using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso a las empresas del sistema.</summary>
public sealed class RepositorioEmpresas : IRepositorioEmpresas
{
    private readonly SigaDbContext _db;

    public RepositorioEmpresas(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Empresa>> ListarAsync(
        bool incluirInactivas,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Empresas.AsNoTracking();

        if (!incluirInactivas)
        {
            consulta = consulta.Where(e => e.Activo);
        }

        return await consulta
            .OrderBy(e => e.Nombre)
            .ToListAsync(cancellationToken);
    }

    public Task<Empresa?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Empresas.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<bool> ExisteNombreAsync(
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Empresas.AnyAsync(
            e => e.Nombre == nombre && (excluirId == null || e.Id != excluirId),
            cancellationToken);

    public void Agregar(Empresa empresa) => _db.Empresas.Add(empresa);
}
