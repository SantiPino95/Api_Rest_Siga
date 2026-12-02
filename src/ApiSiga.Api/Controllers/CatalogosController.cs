using ApiSiga.Contracts.Catalogos;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Catálogo de tipos de evento de la empresa. CRUD estándar.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/tipos-evento")]
public sealed class TiposEventoController : ControllerBase
{
    private readonly IServicioTiposEvento _servicio;

    public TiposEventoController(IServicioTiposEvento servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TipoEventoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<TipoEventoDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.ListarAsync(empresaId, incluirInactivos, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TipoEventoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TipoEventoDto>> Obtener(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TipoEventoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TipoEventoDto>> Crear(
        [FromBody] CrearTipoEventoDto dto,
        CancellationToken cancellationToken)
    {
        var tipo = await _servicio.CrearAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = tipo.Id }, tipo);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TipoEventoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TipoEventoDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarTipoEventoDto dto,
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
    public async Task<IActionResult> Desactivar(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _servicio.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}

/// <summary>
/// Catálogo de tipos de tarea de la empresa. CRUD estándar.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/tipos-tarea")]
public sealed class TiposTareaController : ControllerBase
{
    private readonly IServicioTiposTarea _servicio;

    public TiposTareaController(IServicioTiposTarea servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TipoTareaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<TipoTareaDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.ListarAsync(empresaId, incluirInactivos, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TipoTareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TipoTareaDto>> Obtener(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TipoTareaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TipoTareaDto>> Crear(
        [FromBody] CrearTipoTareaDto dto,
        CancellationToken cancellationToken)
    {
        var tipo = await _servicio.CrearAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = tipo.Id }, tipo);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TipoTareaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TipoTareaDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarTipoTareaDto dto,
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
    public async Task<IActionResult> Desactivar(
        Guid id,
        CancellationToken cancellationToken)
    {
        await _servicio.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
