using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>
/// Bitácora de operaciones offline. La clave de idempotencia evita aplicar dos veces
/// la misma operación cuando el dispositivo reintenta después de recuperar conexión.
/// </summary>
public interface IRepositorioOperacionesSincronizacion
{
    /// <summary>Busca una operación ya procesada por su clave de idempotencia.</summary>
    Task<OperacionSincronizacion?> ObtenerPorClaveAsync(
        string claveIdempotencia,
        CancellationToken cancellationToken = default);

    /// <summary>Marca una operación nueva para insertar en la bitácora.</summary>
    void Agregar(OperacionSincronizacion operacion);
}
