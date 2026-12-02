using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso a contratistas y a su vínculo con usuarios.</summary>
public sealed class RepositorioContratistas : IRepositorioContratistas
{
    private readonly SigaDbContext _db;

    public RepositorioContratistas(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Contratista>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Contratistas
            .AsNoTracking()
            .Include(c => c.Usuario)
            .AsQueryable();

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

    public Task<Contratista?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Contratistas
            .Include(c => c.Usuario)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Contratista?> ObtenerPorUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        _db.Contratistas.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId, cancellationToken);

    public Task<Contratista?> ObtenerPorNombreAsync(
        Guid empresaId,
        string nombre,
        CancellationToken cancellationToken = default) =>
        _db.Contratistas.FirstOrDefaultAsync(
            c => c.EmpresaId == empresaId && c.Nombre == nombre,
            cancellationToken);

    public Task<bool> ExisteNombreAsync(
        Guid empresaId,
        string nombre,
        Guid? excluirId = null,
        CancellationToken cancellationToken = default) =>
        _db.Contratistas.AnyAsync(
            c => c.EmpresaId == empresaId
                 && c.Nombre == nombre
                 && (excluirId == null || c.Id != excluirId),
            cancellationToken);

    public void Agregar(Contratista contratista) => _db.Contratistas.Add(contratista);
}
