// ============================================================================
// DTOs de campañas. Una campaña agrupa un cultivo y varios potreros durante un
// período. Cada potrero dentro de la campaña (CampanaPotrero) tiene su propio
// ciclo, porque puede cerrarse antes que el resto.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Campanas;

/// <summary>Asignación de un potrero a una campaña, con sus fechas y estado.</summary>
public sealed record CampanaPotreroDto(
    Guid Id,
    Guid PotreroId,
    string PotreroNombre,
    DateTime FechaInicio,
    DateTime? FechaFin,
    EstadoCampana Estado,
    long Version);

/// <summary>Campaña completa con la lista de potreros que la componen.</summary>
public sealed record CampanaDto(
    Guid Id,
    Guid EmpresaId,
    string Nombre,
    Guid CultivoId,
    string CultivoNombre,
    DateTime FechaInicio,
    DateTime? FechaFin,
    EstadoCampana Estado,
    DateTime FechaCreacion,
    long Version,
    IReadOnlyList<CampanaPotreroDto> Potreros);

/// <summary>Cuerpo para crear una campaña.</summary>
public sealed class CrearCampanaDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El cultivo es obligatorio.")]
    public Guid CultivoId { get; set; }

    public DateTime FechaInicio { get; set; } = DateTime.UtcNow.Date;

    public DateTime? FechaFin { get; set; }

    /// <summary>Potreros que se incluirán en la campaña. Debe haber al menos uno.</summary>
    public List<Guid> PotreroIds { get; set; } = [];
}

/// <summary>Cuerpo para actualizar una campaña existente.</summary>
public sealed class ActualizarCampanaDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El cultivo es obligatorio.")]
    public Guid CultivoId { get; set; }

    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public EstadoCampana Estado { get; set; } = EstadoCampana.Planificada;

    /// <summary>
    /// Si viene null se conservan los potreros actuales. Si viene una lista,
    /// reemplaza la selección anterior (las bajas son lógicas).
    /// </summary>
    public List<Guid>? PotreroIds { get; set; }

    /// <summary>Versión leída por el cliente. Sirve para detectar ediciones simultáneas.</summary>
    public long Version { get; set; }
}

/// <summary>Cuerpo para cerrar un potrero dentro de una campaña.</summary>
public sealed class CerrarCampanaPotreroDto
{
    /// <summary>Si no se indica, se usa la fecha y hora actual en UTC.</summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>Versión del potrero de campaña. Si se indica, se valida la concurrencia.</summary>
    public long? Version { get; set; }
}
