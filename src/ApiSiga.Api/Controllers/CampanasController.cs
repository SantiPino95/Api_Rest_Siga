using ApiSiga.Contracts.Campanas;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Controlador delgado: solo traduce HTTP a llamadas del servicio.
/// La autorización, validación y reglas de negocio viven en Core.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/campanas")]
public sealed class CampanasController : ControllerBase
{
    private readonly IServicioCampanas _campanas;

    public CampanasController(IServicioCampanas campanas)
    {
        _campanas = campanas;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CampanaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<CampanaDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] bool incluirAnuladas = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _campanas.ListarAsync(
            empresaId, incluirAnuladas, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CampanaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CampanaDto>> Obtener(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _campanas.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CampanaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampanaDto>> Crear(
        [FromBody] CrearCampanaDto dto,
        CancellationToken cancellationToken)
    {
        var campana = await _campanas.CrearAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(Obtener), new { id = campana.Id }, campana);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CampanaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampanaDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarCampanaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _campanas.ActualizarAsync(id, dto, cancellationToken));
    }

    [HttpPut("{id:guid}/potreros/{campanaPotreroId:guid}/cerrar")]
    [ProducesResponseType(typeof(CampanaPotreroDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CampanaPotreroDto>> CerrarPotrero(
        Guid id,
        Guid campanaPotreroId,
        [FromBody] CerrarCampanaPotreroDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _campanas.CerrarPotreroAsync(
            id, campanaPotreroId, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Anular(Guid id, CancellationToken cancellationToken)
    {
        await _campanas.AnularAsync(id, cancellationToken);
        return NoContent();
    }
}
