using ApiSiga.Contracts.Auth;
using ApiSiga.Core.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiSiga.Api.Controllers;

/// <summary>
/// Endpoints de autenticación: iniciar sesión, consultar el usuario actual y
/// cerrar sesión.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IServicioAutenticacion _autenticacion;

    public AuthController(IServicioAutenticacion autenticacion)
    {
        _autenticacion = autenticacion;
    }

    /// <summary>Inicia sesión y devuelve el token JWT. Es el único endpoint público.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RespuestaInicioSesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RespuestaInicioSesionDto>> IniciarSesion(
        [FromBody] IniciarSesionDto dto,
        CancellationToken cancellationToken)
    {
        return Ok(await _autenticacion.IniciarSesionAsync(dto, cancellationToken));
    }

    /// <summary>Devuelve los datos del usuario dueño del token.</summary>
    [HttpGet("yo")]
    [ProducesResponseType(typeof(UsuarioSesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioSesionDto>> Yo(CancellationToken cancellationToken)
    {
        return Ok(await _autenticacion.ObtenerSesionActualAsync(cancellationToken));
    }

    /// <summary>Cierra la sesión actual (elimina el token de la base).</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CerrarSesion(CancellationToken cancellationToken)
    {
        await _autenticacion.CerrarSesionAsync(cancellationToken);
        return NoContent();
    }
}
