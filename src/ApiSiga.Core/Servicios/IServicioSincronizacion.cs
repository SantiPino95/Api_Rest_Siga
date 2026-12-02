using ApiSiga.Contracts.Sincronizacion;

namespace ApiSiga.Core.Servicios;

/// <summary>
/// Procesa operaciones que el cliente móvil acumuló sin conexión.
/// La autorización se vuelve a evaluar en el servidor con el token del usuario.
/// </summary>
public interface IServicioSincronizacion
{
    /// <summary>Procesa el lote de operaciones y devuelve el resultado de cada una.</summary>
    Task<IReadOnlyList<ResultadoSincronizacionDto>> ProcesarAsync(
        IReadOnlyList<OperacionSincronizacionDto> operaciones,
        CancellationToken cancellationToken = default);
}
