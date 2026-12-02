using ApiSiga.Contracts.Sincronizacion;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Punto de entrada para clientes offline (futuro móvil React Native).
/// El servidor revalida permisos, versiones y solapamientos de cada operación.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/sincronizacion")]
public sealed class SincronizacionController : ControllerBase
{
    private readonly IServicioSincronizacion _sincronizacion;

    public SincronizacionController(IServicioSincronizacion sincronizacion)
    {
        _sincronizacion = sincronizacion;
    }

    [HttpPost]
    [ProducesResponseType(typeof(IReadOnlyList<ResultadoSincronizacionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ResultadoSincronizacionDto>>> Procesar(
        [FromBody] SolicitudSincronizacionDto solicitud,
        CancellationToken cancellationToken)
    {
        return Ok(await _sincronizacion.ProcesarAsync(solicitud.Operaciones, cancellationToken));
    }
}
