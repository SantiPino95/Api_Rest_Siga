// ============================================================================
// DTOs de sincronización offline. La app móvil puede trabajar sin conexión y
// luego enviar un lote de operaciones. Cada operación lleva una clave de
// idempotencia para que un reintento no se aplique dos veces.
// ============================================================================

using System.Text.Json;

namespace ApiSiga.Contracts.Sincronizacion;

/// <summary>Acción que el cliente ejecutó localmente y quiere replicar en el servidor.</summary>
public enum AccionSincronizacion
{
    Crear,
    Actualizar,
    Eliminar
}

/// <summary>
/// Operación acumulada por un cliente offline. La <see cref="ClaveIdempotencia"/>
/// la genera el dispositivo y debe mantenerse igual en cada reintento.
/// </summary>
public sealed record OperacionSincronizacionDto(
    string ClaveIdempotencia,
    string Entidad,
    AccionSincronizacion Accion,
    Guid EntidadId,
    long? Version,
    JsonElement Datos);

/// <summary>Cuerpo del POST de sincronización: el lote completo de operaciones.</summary>
public sealed class SolicitudSincronizacionDto
{
    public List<OperacionSincronizacionDto> Operaciones { get; set; } = [];
}

/// <summary>
/// Resultado que el cliente usa para reconciliar su copia local: le dice qué se
/// aceptó, qué se duplicó, qué chocó y qué falló.
/// </summary>
public sealed record ResultadoSincronizacionDto(
    string ClaveIdempotencia,
    string Entidad,
    Guid EntidadId,
    ResultadoSincronizacion Resultado,
    string? Detalle,
    Guid? IdServidor,
    long? VersionServidor);
