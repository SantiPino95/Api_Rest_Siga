using ApiSiga.Contracts.Catalogos;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de los tipos de evento configurables por empresa.</summary>
public interface IServicioTiposEvento
{
    Task<IReadOnlyList<TipoEventoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<TipoEventoDto> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TipoEventoDto> CrearAsync(CrearTipoEventoDto dto, CancellationToken cancellationToken = default);

    Task<TipoEventoDto> ActualizarAsync(
        Guid id,
        ActualizarTipoEventoDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Desactiva un tipo de evento (baja lógica).</summary>
    Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Gestión de los tipos de tarea configurables por empresa.</summary>
public interface IServicioTiposTarea
{
    Task<IReadOnlyList<TipoTareaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<TipoTareaDto> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TipoTareaDto> CrearAsync(CrearTipoTareaDto dto, CancellationToken cancellationToken = default);

    Task<TipoTareaDto> ActualizarAsync(
        Guid id,
        ActualizarTipoTareaDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Desactiva un tipo de tarea (baja lógica).</summary>
    Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default);
}
