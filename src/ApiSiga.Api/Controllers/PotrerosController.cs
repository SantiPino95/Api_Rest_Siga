using ApiSiga.Contracts.Potreros;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>Potreros de cada establecimiento. CRUD estándar.</summary>
[ApiController]
[Authorize]
[Route("api/v1/potreros")]
public sealed class PotrerosController : ControllerBase
{
    private readonly IServicioPotreros _potreros;

    public PotrerosController(IServicioPotreros potreros)
    {
        _potreros = potreros;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PotreroDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PotreroDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] Guid? establecimientoId = null,
        [FromQuery] bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _potreros.ListarAsync(
            empresaId, establecimientoId, incluirInactivos, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PotreroDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PotreroDto>> Obtener(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _potreros.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(PotreroDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PotreroDto>> Crear(
        [FromBody] CrearPotreroDto dto,
        CancellationToken cancellationToken)
    {
        var potrero = await _potreros.CrearAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(Obtener), new { id = potrero.Id }, potrero);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(PotreroDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PotreroDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarPotreroDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _potreros.ActualizarAsync(id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Desactivar(Guid id, CancellationToken cancellationToken)
    {
        await _potreros.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
