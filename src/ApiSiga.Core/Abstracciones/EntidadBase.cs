namespace ApiSiga.Core.Abstracciones;

/// <summary>
/// Campos comunes de auditoría y control de concurrencia.
/// Las fechas se guardan en UTC; la API las expone en UTC.
/// </summary>
public interface IEntidadAuditable
{
    /// <summary>Identificador único del registro.</summary>
    Guid Id { get; set; }

    /// <summary>Fecha de creación del registro, en UTC.</summary>
    DateTime FechaCreacion { get; set; }

    /// <summary>Usuario (email) que creó el registro.</summary>
    string? CreadoPor { get; set; }

    /// <summary>Fecha de la última modificación, en UTC.</summary>
    DateTime? FechaActualizacion { get; set; }

    /// <summary>Usuario (email) que hizo la última modificación.</summary>
    string? ActualizadoPor { get; set; }

    /// <summary>Versión usada para detectar ediciones simultáneas.</summary>
    long Version { get; set; }
}

/// <summary>Implementación base que ya trae los campos de auditoría resueltos.</summary>
public abstract class EntidadBase : IEntidadAuditable
{
    /// <summary>Identificador único generado automáticamente.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Fecha de creación; la completa el interceptor de auditoría.</summary>
    public DateTime FechaCreacion { get; set; }

    /// <summary>Email del usuario que creó el registro; lo completa la auditoría.</summary>
    public string? CreadoPor { get; set; }

    /// <summary>Fecha de la última modificación; la completa la auditoría.</summary>
    public DateTime? FechaActualizacion { get; set; }

    /// <summary>Email del usuario que modificó por última vez; lo completa la auditoría.</summary>
    public string? ActualizadoPor { get; set; }

    /// <summary>Token de concurrencia optimista. Se incrementa en cada edición.</summary>
    public long Version { get; set; } = 1;
}

/// <summary>
/// Entidad de negocio que siempre pertenece a una empresa.
/// <see cref="EmpresaId"/> se denormaliza para el filtro global y el trabajo offline.
/// </summary>
public abstract class EntidadEmpresa : EntidadBase
{
    /// <summary>Empresa a la que pertenece el registro. Es la base del aislamiento.</summary>
    public Guid EmpresaId { get; set; }
}
