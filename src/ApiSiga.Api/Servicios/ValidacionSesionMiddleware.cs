using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;
using Microsoft.Extensions.DependencyInjection;

namespace ApiSiga.Api.Servicios;

/// <summary>
/// El JWT es stateless: sin esta comprobación, un token emitido antes de un
/// reemplazo o logout seguiría siendo válido hasta su expiración.
/// </summary>
public sealed class ValidacionSesionMiddleware
{
    private readonly RequestDelegate _siguiente;

    public ValidacionSesionMiddleware(RequestDelegate siguiente)
    {
        _siguiente = siguiente;
    }

    /// <summary>
    /// Comprueba que el usuario y el token de la petición sigan correspondiendo a
    /// la sesión activa, o lanza un error de autenticación.
    /// </summary>
    public async Task InvokeAsync(HttpContext contexto)
    {
        var principal = contexto.User;

        if (principal?.Identity?.IsAuthenticated == true)
        {
            var idUsuario = principal.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            var idToken = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);

            if (!Guid.TryParse(idUsuario, out var usuarioId) || !Guid.TryParse(idToken, out var tokenId))
            {
                throw new ErrorDeAutenticacion(
                    "La sesión no es válida. Iniciá sesión nuevamente.");
            }

            var repositorio = contexto.RequestServices.GetRequiredService<IRepositorioSesiones>();

            var vigente = await repositorio.EsValidaAsync(
                usuarioId, tokenId, DateTime.UtcNow, contexto.RequestAborted);

            if (!vigente)
            {
                throw new ErrorDeAutenticacion(
                    "La sesión se cerró o se inició en otro dispositivo. Iniciá sesión nuevamente.");
            }
        }

        await _siguiente(contexto);
    }
}
