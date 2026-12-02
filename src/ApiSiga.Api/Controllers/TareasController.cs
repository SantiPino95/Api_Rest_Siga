using ApiSiga.Contracts;
using ApiSiga.Contracts.Tareas;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Tareas y su ciclo de vida. Los endpoints /asignar, /realizar, /verificar y
/// /anular cambian el estado según las reglas del servicio.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/tareas")]
public sealed class TareasController : ControllerBase
{
    private readonly IServicioTareas _servicio;

    public TareasController(IServicioTareas servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TareaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<TareaDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] Guid? campanaId = null,
        [FromQuery] Guid? potreroId = null,
        [FromQuery] EstadoTarea? estado = null,
        [FromQuery] Guid? ejecutorId = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        [FromQuery] bool incluirAnuladas = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.ListarAsync(
            empresaId, campanaId, potreroId, estado, ejecutorId,
            desde, hasta, incluirAnuladas, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TareaDto>> Obtener(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TareaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TareaDto>> Crear(
        [FromBody] CrearTareaDto dto,
        CancellationToken cancellationToken)
    {
        var tarea = await _servicio.CrearAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = tarea.Id }, tarea);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TareaDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarTareaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.ActualizarAsync(id, dto, cancellationToken));
    }

    /// <summary>Pasa la tarea a estado Asignada con un ejecutor.</summary>
    [HttpPut("{id:guid}/asignar")]
    [ProducesResponseType(typeof(TareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TareaDto>> Asignar(
        Guid id,
        [FromBody] AsignarTareaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.AsignarAsync(id, dto, cancellationToken));
    }

    /// <summary>Registra la realización y calcula el costo de los recursos.</summary>
    [HttpPut("{id:guid}/realizar")]
    [ProducesResponseType(typeof(TareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TareaDto>> Realizar(
        Guid id,
        [FromBody] RealizarTareaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.RealizarAsync(id, dto, cancellationToken));
    }

    /// <summary>Verifica una tarea realizada y la cierra.</summary>
    [HttpPut("{id:guid}/verificar")]
    [ProducesResponseType(typeof(TareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TareaDto>> Verificar(
        Guid id,
        [FromBody] VerificarTareaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.VerificarAsync(id, dto, cancellationToken));
    }

    /// <summary>Anula una tarea que todavía no fue verificada.</summary>
    [HttpPut("{id:guid}/anular")]
    [ProducesResponseType(typeof(TareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TareaDto>> Anular(
        Guid id,
        [FromBody] AnularTareaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.AnularAsync(id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Desactivar(
        Guid id,
        [FromQuery] string? motivoAnulacion = null,
        CancellationToken cancellationToken = default)
    {
        await _servicio.DesactivarAsync(id, motivoAnulacion, cancellationToken);
        return NoContent();
    }
}
