using ApiSiga.Contracts;
using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Core.Entidades;

/// <summary>
/// Registro inmutable de cambios sobre entidades de negocio. Lo escribe el
/// interceptor de auditoría cada vez que se guarda algo en la base.
/// </summary>
public class Auditoria
{
    /// <summary>Identificador único del registro de auditoría.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Empresa afectada, para poder filtrar la bitácora por empresa.</summary>
    public Guid? EmpresaId { get; set; }

    /// <summary>Usuario que hizo el cambio.</summary>
    public Guid? UsuarioId { get; set; }

    /// <summary>Momento exacto del cambio, en UTC.</summary>
    public DateTime FechaHoraUtc { get; set; }

    /// <summary>Nombre de la tabla/entidad modificada (por ejemplo "Empresa").</summary>
    public string Entidad { get; set; } = string.Empty;

    /// <summary>Id del registro afectado dentro de esa entidad.</summary>
    public Guid EntidadId { get; set; }

    /// <summary>Tipo de cambio: alta, edición, desactivación o anulación.</summary>
    public AccionAuditoria Accion { get; set; }

    /// <summary>Estado del registro antes del cambio, serializado como JSON.</summary>
    public string? DatosAnteriores { get; set; }

    /// <summary>Estado del registro después del cambio, serializado como JSON.</summary>
    public string? DatosNuevos { get; set; }
}

/// <summary>
/// Bitácora de operaciones enviadas desde el móvil, para idempotencia y resolución de conflictos.
/// </summary>
public class OperacionSincronizacion
{
    /// <summary>Identificador único de la operación registrada.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Empresa a la que pertenece la operación.</summary>
    public Guid? EmpresaId { get; set; }

    /// <summary>Usuario que originó la operación.</summary>
    public Guid? UsuarioId { get; set; }

    /// <summary>Nombre de la entidad operada (por ejemplo "potrero").</summary>
    public string Entidad { get; set; } = string.Empty;

    /// <summary>Id del registro afectado en el cliente.</summary>
    public Guid EntidadId { get; set; }

    /// <summary>Clave generada en el dispositivo que evita duplicados al reintentar.</summary>
    public string ClaveIdempotencia { get; set; } = string.Empty;

    /// <summary>Resultado final de aplicar la operación.</summary>
    public ResultadoSincronizacion Resultado { get; set; }

    /// <summary>Momento en que se procesó la operación, en UTC.</summary>
    public DateTime FechaHoraUtc { get; set; }

    /// <summary>Texto de detalle o de error para mostrar al cliente.</summary>
    public string? Detalle { get; set; }
}
