namespace ApiSiga.Core.Repositorios;

/// <summary>
/// Unidad de trabajo. Agrupa el SaveChangesAsync y traduce los conflictos de
/// concurrencia de EF Core a errores de aplicación (HTTP 409).
/// </summary>
public interface IUnidadDeTrabajo
{
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Descarta los cambios rastreados. Se usa al procesar lotes offline para que
    /// una operación fallida no contamine la siguiente.
    /// </summary>
    void DescartarCambios();
}
