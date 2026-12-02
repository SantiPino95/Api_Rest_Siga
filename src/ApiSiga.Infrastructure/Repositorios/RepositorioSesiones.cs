using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso a las sesiones activas, usadas para la regla de sesión única.</summary>
public sealed class RepositorioSesiones : IRepositorioSesiones
{
    private readonly SigaDbContext _db;

    public RepositorioSesiones(SigaDbContext db)
    {
        _db = db;
    }

    public Task<SesionUsuario?> ObtenerPorUsuarioAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default) =>
        _db.SesionesUsuario
            .FirstOrDefaultAsync(s => s.UsuarioId == usuarioId, cancellationToken);

    public Task<bool> EsValidaAsync(
        Guid usuarioId,
        Guid tokenId,
        DateTime ahoraUtc,
        CancellationToken cancellationToken = default) =>
        _db.SesionesUsuario
            .AnyAsync(
                s => s.UsuarioId == usuarioId
                     && s.TokenId == tokenId
                     && s.ExpiraUtc > ahoraUtc
                     && s.Usuario.Activo,
                cancellationToken);

    public void Agregar(SesionUsuario sesion) => _db.SesionesUsuario.Add(sesion);

    public void Eliminar(SesionUsuario sesion) => _db.SesionesUsuario.Remove(sesion);
}
