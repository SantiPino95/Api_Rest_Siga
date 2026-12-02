using ApiSiga.Contracts;
using ApiSiga.Contracts.Reportes;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Reportes de solo lectura: actividad, costos y resumen de tareas.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/reportes")]
public sealed class ReportesController : ControllerBase
{
    private readonly IServicioReportes _servicio;

    public ReportesController(IServicioReportes servicio)
    {
        _servicio = servicio;
    }

    [HttpGet("actividad")]
    [ProducesResponseType(typeof(ActividadReporteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ActividadReporteDto>> Actividad(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.ActividadAsync(
            empresaId, desde, hasta, cancellationToken));
    }

    [HttpGet("costos")]
    [ProducesResponseType(typeof(CostosReporteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CostosReporteDto>> Costos(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] Guid? campanaId = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.CostosAsync(
            empresaId, campanaId, cancellationToken));
    }

    [HttpGet("tareas")]
    [ProducesResponseType(typeof(TareasReporteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TareasReporteDto>> Tareas(
        [FromQuery] Guid? empresaId = null,
        [FromQuery] EstadoTarea? estado = null,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _servicio.TareasAsync(
            empresaId, estado, cancellationToken));
    }
}
