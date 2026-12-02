// ============================================================================
// DTOs de auditoría: lo que la API devuelve al consultar la bitácora de cambios.
// Un DTO (Data Transfer Object) es un objeto plano pensado solo para transportar
// datos entre la API y sus clientes.
// ============================================================================

namespace ApiSiga.Contracts.Auditoria;

/// <summary>
/// Un registro de auditoría ya listo para mostrarse en la web.
/// Incluye el nombre y el correo del actor para no obligar al cliente a buscarlos.
/// </summary>
public sealed record AuditoriaDto(
    Guid Id,
    Guid? EmpresaId,
    Guid? UsuarioId,
    string? Actor,
    string? ActorEmail,
    DateTime FechaHoraUtc,
    string Entidad,
    Guid EntidadId,
    AccionAuditoria Accion,
    string? DatosAnteriores,
    string? DatosNuevos);

/// <summary>
/// Respuesta paginada de auditoría. Se pagina para no devolver miles de filas
/// en una sola llamada.
/// </summary>
public sealed record AuditoriaPaginadaDto(
    IReadOnlyList<AuditoriaDto> Items,
    int Pagina,
    int TamanoPagina,
    int Total);
