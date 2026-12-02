// ============================================================================
// DTOs de catálogos: tipos de evento y tipos de tarea.
// Son listas configurables por empresa que se usan al registrar eventos y tareas.
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace ApiSiga.Contracts.Catalogos;

/// <summary>Tipo de evento (por ejemplo: Siembra, Aplicación, Cosecha).</summary>
public sealed record TipoEventoDto(
    Guid Id,
    Guid EmpresaId,
    string Nombre,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un tipo de evento.</summary>
public sealed class CrearTipoEventoDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Cuerpo para actualizar un tipo de evento.</summary>
public sealed class ActualizarTipoEventoDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}

/// <summary>Tipo de tarea (por ejemplo: Pulverización, Fertilización, Cosecha).</summary>
public sealed record TipoTareaDto(
    Guid Id,
    Guid EmpresaId,
    string Nombre,
    bool Activo,
    DateTime FechaCreacion,
    long Version);

/// <summary>Cuerpo para crear un tipo de tarea.</summary>
public sealed class CrearTipoTareaDto
{
    /// <summary>Solo lo usa el administrador general. Para el resto se toma del token.</summary>
    public Guid? EmpresaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>Cuerpo para actualizar un tipo de tarea.</summary>
public sealed class ActualizarTipoTareaDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar 100 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
    public long Version { get; set; }
}
