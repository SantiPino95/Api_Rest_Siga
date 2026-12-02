// ============================================================================
// DTOs de eventos de campo. Un evento es algo que ocurrió en un potrero
// (siembra, aplicación, cosecha, etc.) y puede tener fotos asociadas.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Eventos;

/// <summary>
/// Foto adjunta a un evento. La API nunca expone la ruta física del archivo:
/// guarda una referencia relativa y un hash de integridad.
/// </summary>
public sealed record FotografiaDto(
    Guid Id,
    Guid EventoId,
    DateTime FechaCaptura,
    double? Latitud,
    double? Longitud,
    string Archivo,
    bool Visible,
    string? MotivoOcultamiento,
    DateTime FechaCreacion,
    long Version);

/// <summary>
/// Evento completo tal como se devuelve al cliente, incluyendo el potrero,
/// el tipo de evento y todas sus fotografías.
/// </summary>
public sealed record EventoDto(
    Guid Id,
    Guid EmpresaId,
    Guid CampanaPotreroId,
    string PotreroNombre,
    Guid TipoEventoId,
    string TipoEventoNombre,
    DateTime Fecha,
    string? Descripcion,
    string? Ubicacion,
    double? Latitud,
    double? Longitud,
    Guid? RegistradoPorId,
    string? RegistradoPor,
    EstadoEvento Estado,
    string? MotivoAnulacion,
    DateTime FechaCreacion,
    long Version,
    IReadOnlyList<FotografiaDto> Fotografias);

/// <summary>Cuerpo para registrar un evento nuevo.</summary>
public sealed class CrearEventoDto
{
    /// <summary>
    /// Identificador generado por el cliente offline. Si se informa, el servidor
    /// conserva ese GUID y un reintento con el mismo Id no duplica el evento.
    /// </summary>
    public Guid? Id { get; set; }

    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El potrero de campaña es obligatorio.")]
    public Guid CampanaPotreroId { get; set; }

    [Required(ErrorMessage = "El tipo de evento es obligatorio.")]
    public Guid TipoEventoId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    [StringLength(2000, ErrorMessage = "La descripción no puede superar 2000 caracteres.")]
    public string? Descripcion { get; set; }

    [StringLength(300, ErrorMessage = "La ubicación no puede superar 300 caracteres.")]
    public string? Ubicacion { get; set; }

    [Range(-90, 90, ErrorMessage = "La latitud debe estar entre -90 y 90.")]
    public double? Latitud { get; set; }

    [Range(-180, 180, ErrorMessage = "La longitud debe estar entre -180 y 180.")]
    public double? Longitud { get; set; }
}

/// <summary>Cuerpo para modificar un evento existente. La versión evita pisar cambios ajenos.</summary>
public sealed class ActualizarEventoDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El tipo de evento es obligatorio.")]
    public Guid TipoEventoId { get; set; }

    public DateTime Fecha { get; set; }

    [StringLength(2000, ErrorMessage = "La descripción no puede superar 2000 caracteres.")]
    public string? Descripcion { get; set; }

    [StringLength(300, ErrorMessage = "La ubicación no puede superar 300 caracteres.")]
    public string? Ubicacion { get; set; }

    [Range(-90, 90, ErrorMessage = "La latitud debe estar entre -90 y 90.")]
    public double? Latitud { get; set; }

    [Range(-180, 180, ErrorMessage = "La longitud debe estar entre -180 y 180.")]
    public double? Longitud { get; set; }

    public long Version { get; set; }
}

/// <summary>Cuerpo para anular un evento. La anulación es lógica: el registro no se borra.</summary>
public sealed class AnularEventoDto
{
    [StringLength(500, ErrorMessage = "El motivo no puede superar 500 caracteres.")]
    public string? MotivoAnulacion { get; set; }
}

/// <summary>Cuerpo para ocultar una foto de un evento sin borrarla del disco.</summary>
public sealed class OcultarFotografiaDto
{
    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(500, ErrorMessage = "El motivo no puede superar 500 caracteres.")]
    public string Motivo { get; set; } = string.Empty;

    public long Version { get; set; }
}
