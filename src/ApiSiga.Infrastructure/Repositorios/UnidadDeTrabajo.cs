using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Traduce los conflictos de concurrencia de EF Core al error de aplicación
/// que la API expone como HTTP 409.
/// </summary>
public sealed class UnidadDeTrabajo : IUnidadDeTrabajo
{
    private readonly SigaDbContext _db;

    public UnidadDeTrabajo(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ErrorDeConflicto(
                "El registro fue modificado por otro usuario. Recargá los datos.");
        }
        catch (DbUpdateException error) when (EsViolacionDeUnicidad(error))
        {
            throw new ErrorDeConflicto(
                "El registro entra en conflicto con datos existentes.");
        }
    }

    public void DescartarCambios() => _db.ChangeTracker.Clear();

    /// <summary>
    /// Detecta la violación de un índice único sin depender del proveedor:
    /// SQL Server (2601/2627) en producción y SQLite (UNIQUE constraint) en pruebas.
    /// </summary>
    private static bool EsViolacionDeUnicidad(DbUpdateException error)
    {
        for (var actual = error.InnerException; actual is not null; actual = actual.InnerException)
        {
            var tipo = actual.GetType().Name;

            if (tipo == "SqliteException"
                && actual.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (tipo == "SqlException"
                && actual.GetType().GetProperty("Number")?.GetValue(actual) is int numero
                && numero is 2601 or 2627)
            {
                return true;
            }
        }

        return false;
    }
}
