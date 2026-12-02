using ApiSiga.Contracts.Eventos;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Eventos de campo y sus fotografías. Incluye la subida de imágenes y la
/// descarga del archivo.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/eventos")]
public sealed class EventosController : ControllerBase
{
    private readonly IServicioEventos _servicio;

    public EventosController(IServicioEventos servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EventoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<EventoDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] Guid? campanaId = null,
        [FromQuery] Guid? potreroId = null,
        [FromQuery] Guid? tipoEventoId = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        [FromQuery] bool incluirAnulados = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.ListarAsync(
            empresaId, campanaId, potreroId, tipoEventoId,
            desde, hasta, incluirAnulados, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EventoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventoDto>> Obtener(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(EventoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EventoDto>> Crear(
        [FromBody] CrearEventoDto dto,
        CancellationToken cancellationToken)
    {
        var evento = await _servicio.CrearAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = evento.Id }, evento);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(EventoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EventoDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarEventoDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.ActualizarAsync(id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Anular(
        Guid id,
        [FromQuery] string? motivoAnulacion = null,
        CancellationToken cancellationToken = default)
    {
        await _servicio.AnularAsync(id, motivoAnulacion, cancellationToken);
        return NoContent();
    }

    /// <summary>Sube una foto (máximo 10 MB) asociada al evento.</summary>
    [HttpPost("{id:guid}/fotografias")]
    [RequestSizeLimit(10_000_000)]
    [ProducesResponseType(typeof(FotografiaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FotografiaDto>> AgregarFotografia(
        Guid id,
        IFormFile archivo,
        [FromForm] DateTime? fechaCaptura = null,
        [FromForm] double? latitud = null,
        [FromForm] double? longitud = null,
        [FromForm(Name = "id")] Guid? fotoId = null,
        CancellationToken cancellationToken = default)
    {
        if (archivo is null || archivo.Length == 0)
        {
            throw new ErrorDeValidacion("Debe enviar un archivo de imagen.");
        }

        await using var contenido = archivo.OpenReadStream();

        var fotografia = await _servicio.AgregarFotografiaAsync(
            id, contenido, archivo.FileName, archivo.ContentType,
            fechaCaptura, latitud, longitud, fotoId, cancellationToken);

        return Created($"/api/v1/eventos/{id}/fotografias/{fotografia.Id}", fotografia);
    }

    /// <summary>Oculta una foto indicando el motivo (no borra el archivo).</summary>
    [HttpPut("{id:guid}/fotografias/{fotoId:guid}/ocultar")]
    [ProducesResponseType(typeof(FotografiaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FotografiaDto>> OcultarFotografia(
        Guid id,
        Guid fotoId,
        [FromBody] OcultarFotografiaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.OcultarFotografiaAsync(
            id, fotoId, dto, cancellationToken));
    }

    /// <summary>Baja lógica de una foto (la oculta, conservando la evidencia).</summary>
    [HttpDelete("{id:guid}/fotografias/{fotoId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarFotografia(
        Guid id,
        Guid fotoId,
        CancellationToken cancellationToken)
    {
        await _servicio.EliminarFotografiaAsync(id, fotoId, cancellationToken);
        return NoContent();
    }

    /// <summary>Descarga el archivo de la foto.</summary>
    [HttpGet("{id:guid}/fotografias/{fotoId:guid}/archivo")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AbrirFotografia(
        Guid id,
        Guid fotoId,
        CancellationToken cancellationToken)
    {
        var archivo = await _servicio.AbrirFotografiaAsync(
            id, fotoId, cancellationToken);

        if (archivo is null)
        {
            return NotFound();
        }

        return File(archivo, "application/octet-stream");
    }
}
