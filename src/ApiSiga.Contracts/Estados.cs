// ============================================================================
// Estados compartidos entre la API y sus clientes (web y móvil).
// Se declaran en Contracts para que todos usen exactamente los mismos valores.
// ============================================================================

namespace ApiSiga.Contracts;

/// <summary>
/// Ciclo de vida de una campaña y también de cada potrero dentro de la campaña.
/// </summary>
public enum EstadoCampana
{
    /// <summary>La campaña está cargada pero todavía no comenzó.</summary>
    Planificada,

    /// <summary>La campaña está en curso.</summary>
    Activa,

    /// <summary>La campaña terminó normalmente.</summary>
    Cerrada,

    /// <summary>La campaña se dio de baja lógica; no se borran sus datos.</summary>
    Anulada
}

/// <summary>Estado de un evento de campo registrado por un usuario.</summary>
public enum EstadoEvento
{
    /// <summary>El evento está registrado y visible.</summary>
    Registrado,

    /// <summary>El evento se dio de baja lógica; se conserva para historial.</summary>
    Anulado
}

/// <summary>
/// Máquina de estados de una tarea:
/// Planificada → Asignada → Realizada → Verificada, con anulación posible
/// mientras no esté verificada.
/// </summary>
public enum EstadoTarea
{
    /// <summary>La tarea fue creada pero todavía no tiene ejecutor.</summary>
    Planificada,

    /// <summary>La tarea ya tiene un operario o contratista asignado.</summary>
    Asignada,

    /// <summary>El ejecutor informó el resultado de la tarea.</summary>
    Realizada,

    /// <summary>Un responsable controló y aprobó la tarea realizada.</summary>
    Verificada,

    /// <summary>La tarea se dio de baja lógica antes de ser verificada.</summary>
    Anulada
}

/// <summary>Tipo de cambio que se guarda en la bitácora de auditoría.</summary>
public enum AccionAuditoria
{
    /// <summary>Se creó un registro.</summary>
    Alta,

    /// <summary>Se modificó un registro.</summary>
    Edicion,

    /// <summary>Se desactivó un registro (borrado lógico).</summary>
    Desactivacion,

    /// <summary>Se anuló un registro que sigue existiendo (por ejemplo, una campaña).</summary>
    Anulacion
}

/// <summary>Resultado que el servidor devuelve por cada operación sincronizada.</summary>
public enum ResultadoSincronizacion
{
    /// <summary>La operación se aplicó correctamente.</summary>
    Aceptada,

    /// <summary>La clave de idempotencia ya había sido procesada; no se volvió a aplicar.</summary>
    Duplicada,

    /// <summary>La operación chocó con una regla de negocio o una versión desactualizada.</summary>
    Conflicto,

    /// <summary>La operación no se pudo procesar por un error de validación o interno.</summary>
    Error
}
