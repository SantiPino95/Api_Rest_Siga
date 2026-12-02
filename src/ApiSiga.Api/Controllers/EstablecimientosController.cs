using ApiSiga.Contracts.Establecimientos;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>Establecimientos de la empresa. CRUD estándar.</summary>
[ApiController]
[Authorize]
[Route("api/v1/establecimientos")]
public sealed class EstablecimientosController : ControllerBase
{
    private readonly IServicioEstablecimientos _establecimientos;

    public EstablecimientosController(IServicioEstablecimientos establecimientos)
    {
        _establecimientos = establecimientos;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EstablecimientoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<EstablecimientoDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _establecimientos.ListarAsync(
            empresaId, incluirInactivos, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EstablecimientoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EstablecimientoDto>> Obtener(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _establecimientos.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(EstablecimientoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EstablecimientoDto>> Crear(
        [FromBody] CrearEstablecimientoDto dto,
        CancellationToken cancellationToken)
    {
        var establecimiento = await _establecimientos.CrearAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(Obtener), new { id = establecimiento.Id }, establecimiento);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(EstablecimientoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EstablecimientoDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarEstablecimientoDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _establecimientos.ActualizarAsync(id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Desactivar(Guid id, CancellationToken cancellationToken)
    {
        await _establecimientos.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
