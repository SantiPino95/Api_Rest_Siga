using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>Acceso al registro de operaciones de sincronización offline.</summary>
public sealed class RepositorioOperacionesSincronizacion : IRepositorioOperacionesSincronizacion
{
    private readonly SigaDbContext _db;

    public RepositorioOperacionesSincronizacion(SigaDbContext db)
    {
        _db = db;
    }

    public Task<OperacionSincronizacion?> ObtenerPorClaveAsync(
        string claveIdempotencia,
        CancellationToken cancellationToken = default) =>
        _db.OperacionesSincronizacion
            .AsNoTracking()
            .FirstOrDefaultAsync(
                o => o.ClaveIdempotencia == claveIdempotencia,
                cancellationToken);

    public void Agregar(OperacionSincronizacion operacion) =>
        _db.OperacionesSincronizacion.Add(operacion);
}
