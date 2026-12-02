using ApiSiga.Contracts.Auditoria;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Endpoints de solo lectura de la bitácora de auditoría.
/// Todos requieren usuario autenticado.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/auditoria")]
public sealed class AuditoriaController : ControllerBase
{
    private readonly IServicioAuditoria _servicio;

    public AuditoriaController(IServicioAuditoria servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    [ProducesResponseType(typeof(AuditoriaPaginadaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuditoriaPaginadaDto>> Listar(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] string? entidad = null,
        [FromQuery] string? actor = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 50,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.ListarAsync(
            empresaId, entidad, actor, desde, hasta,
            pagina, tamanoPagina, cancellationToken));
    }
}
