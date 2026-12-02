using ApiSiga.Contracts.Contratistas;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Catálogo de contratistas. El servicio mantiene el vínculo con los usuarios.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/contratistas")]
public sealed class ContratistasController : ControllerBase
{
    private readonly IServicioContratistas _servicio;

    public ContratistasController(IServicioContratistas servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ContratistaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ContratistaDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.ListarAsync(empresaId, incluirInactivos, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ContratistaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContratistaDto>> Obtener(
        Guid id,
        CancellationToken cancellationToken)
    {
        return Ok(await _servicio.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ContratistaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContratistaDto>> Crear(
        [FromBody] CrearContratistaDto dto,
        CancellationToken cancellationToken)
    {
        var contratista = await _servicio.CrearAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = contratista.Id }, contratista);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ContratistaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContratistaDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarContratistaDto dto,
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
