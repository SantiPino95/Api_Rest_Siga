using ApiSiga.Contracts.Empresas;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Empresas del sistema. La mayoría de operaciones está reservada al
/// administrador general.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/empresas")]
public sealed class EmpresasController : ControllerBase
{
    private readonly IServicioEmpresas _empresas;

    public EmpresasController(IServicioEmpresas empresas)
    {
        _empresas = empresas;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmpresaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<EmpresaDto>>> Listar(
        [FromQuery] bool incluirInactivas = false,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _empresas.ListarAsync(incluirInactivas, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EmpresaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmpresaDto>> Obtener(Guid id, CancellationToken cancellationToken)
    {
        return Ok(await _empresas.ObtenerAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(EmpresaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmpresaDto>> Crear(
        [FromBody] CrearEmpresaDto dto,
        CancellationToken cancellationToken)
    {
        var empresa = await _empresas.CrearAsync(dto, cancellationToken);

        return CreatedAtAction(nameof(Obtener), new { id = empresa.Id }, empresa);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(EmpresaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EmpresaDto>> Actualizar(
        Guid id,
        [FromBody] ActualizarEmpresaDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _empresas.ActualizarAsync(id, dto, cancellationToken));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desactivar(Guid id, CancellationToken cancellationToken)
    {
        await _empresas.DesactivarAsync(id, cancellationToken);
        return NoContent();
    }
}
