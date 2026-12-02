using ApiSiga.Contracts.Eventos;

namespace ApiSiga.Core.Servicios;

/// <summary>Registro de eventos de campo y gestión de sus fotografías.</summary>
public interface IServicioEventos
{
    /// <summary>Lista eventos aplicando filtros y el alcance del usuario.</summary>
    Task<IReadOnlyList<EventoDto>> ListarAsync(
        Guid? empresaId = null,
        Guid? campanaId = null,
        Guid? potreroId = null,
        Guid? tipoEventoId = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        bool incluirAnulados = false,
        CancellationToken cancellationToken = default);

    Task<EventoDto> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);
    Task<EventoDto> CrearAsync(CrearEventoDto dto, CancellationToken cancellationToken = default);
    Task<EventoDto> ActualizarAsync(Guid id, ActualizarEventoDto dto, CancellationToken cancellationToken = default);

    /// <summary>Anula un evento (baja lógica) indicando el motivo.</summary>
    Task AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default);

    /// <summary>Guarda una foto asociada al evento (valida tipo y tamaño).</summary>
    Task<FotografiaDto> AgregarFotografiaAsync(
        Guid eventoId,
        Stream contenido,
        string nombreArchivo,
        string? tipoContenido,
        DateTime? fechaCaptura,
        double? latitud,
        double? longitud,
        Guid? id = null,
        CancellationToken cancellationToken = default);

    /// <summary>Oculta una foto sin borrarla del disco.</summary>
    Task<FotografiaDto> OcultarFotografiaAsync(
        Guid eventoId,
        Guid fotografiaId,
        OcultarFotografiaDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Elimina definitivamente una foto.</summary>
    Task EliminarFotografiaAsync(
        Guid eventoId,
        Guid fotografiaId,
        CancellationToken cancellationToken = default);

    /// <summary>Abre el archivo de una foto para descargarlo.</summary>
    Task<Stream?> AbrirFotografiaAsync(
        Guid eventoId,
        Guid fotografiaId,
        CancellationToken cancellationToken = default);
}
