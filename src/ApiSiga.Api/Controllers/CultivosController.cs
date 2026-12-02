using ApiSiga.Contracts.Cultivos;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>Catálogo de cultivos de la empresa. CRUD estándar.</summary>
[ApiController]
[Authorize]
[Route("api/v1/cultivos")]
public sealed class CultivosController : ControllerBase
{
    private readonly IServicioCultivos _cultivos;

    public CultivosController(IServicioCultivos cultivos)
    {
        _cultivos = cultivos;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CultivoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<CultivoDto>>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _cultivos.ListarAsync(
            empresaId, incluirInactivos, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CultivoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CultivoDto>> Obtener(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _cultivos.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CultivoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CultivoDto>> Crear(
        [FromBody] CrearCultivoDto dto,
        CancellationToken cancellationToken)
    {
        var cultivo = await _cultivos.CrearAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(Obtener), new { id = cultivo.Id }, cultivo);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CultivoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CultivoDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarCultivoDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _cultivos.ActualizarAsync(id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Desactivar(Guid id, CancellationToken cancellationToken)
    {
        await _cultivos.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
