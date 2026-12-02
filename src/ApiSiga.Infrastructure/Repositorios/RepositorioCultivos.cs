using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso al catálogo de cultivos de cada empresa.</summary>
public sealed class RepositorioCultivos : IRepositorioCultivos
{
    private readonly SigaDbContext _db;

    public RepositorioCultivos(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Cultivo>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Cultivos.AsNoTracking().AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(c => c.EmpresaId == idEmpresa);
        }

        if (!incluirInactivos)
        {
            consulta = consulta.Where(c => c.Activo);
        }

        return await consulta
            .OrderBy(c => c.Nombre)
            .ToListAsync(cancellationToken);
    }

    public Task<Cultivo?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Cultivos.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Cultivos.AnyAsync(
            c => c.EmpresaId == empresaId
                 && c.Nombre == nombre
                 && (excluirId == null || c.Id != excluirId),
            cancellationToken);

    public void Agregar(Cultivo cultivo) => _db.Cultivos.Add(cultivo);
}
