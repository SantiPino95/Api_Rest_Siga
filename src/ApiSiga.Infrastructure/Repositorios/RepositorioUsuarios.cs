using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Acceso a usuarios, incluyendo sus alcances y la cuenta de administradores
/// generales activos (para no dejar el sistema sin administrador).
/// </summary>
public sealed class RepositorioUsuarios : IRepositorioUsuarios
{
    private readonly SigaDbContext _db;

    public RepositorioUsuarios(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Usuario>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Usuarios
            .AsNoTracking()
            .Include(u => u.Empresa)
            .Include(u => u.Alcances)
                .ThenInclude(a => a.Establecimiento)
            .AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(u => u.EmpresaId == idEmpresa);
        }

        if (!incluirInactivos)
        {
            consulta = consulta.Where(u => u.Activo);
        }

        return await consulta.ToListAsync(cancellationToken);
    }

    public async Task<Usuario?> ObtenerPorIdAsync(
        Guid id,
        bool conDetalle = true,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Usuarios.AsNoTracking().AsQueryable();

        if (conDetalle)
        {
            consulta = consulta
                .Include(u => u.Empresa)
                .Include(u => u.Alcances)
                    .ThenInclude(a => a.Establecimiento);
        }

        return await consulta.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<Usuario?> ObtenerParaEdicionAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Usuarios
            .Include(u => u.Alcances)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<Usuario?> ObtenerPorEmailAsync(
        string email,
        CancellationToken cancellationToken = default) =>
        _db.Usuarios
            .AsNoTracking()
            .Include(u => u.Empresa)
            .Include(u => u.Alcances)
                .ThenInclude(a => a.Establecimiento)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

    public Task<bool> ExisteEmailAsync(
        string email,
        CancellationToken cancellationToken = default) =>
        _db.Usuarios.AnyAsync(u => u.Email == email, cancellationToken);

    public Task<int> ContarAdministradoresGeneralesActivosAsync(
        Guid excluirId,
        CancellationToken cancellationToken = default) =>
        _db.Usuarios.CountAsync(
            u => u.Rol == RolUsuario.AdministradorGeneral
                 && u.Activo
                 && u.Id != excluirId,
            cancellationToken);

    public void Agregar(Usuario usuario) => _db.Usuarios.Add(usuario);

    public void AgregarAlcance(UsuarioAlcance alcance) => _db.UsuarioAlcances.Add(alcance);

    public void EliminarAlcance(UsuarioAlcance alcance) => _db.UsuarioAlcances.Remove(alcance);
}
