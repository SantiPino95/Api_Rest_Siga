using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Servicios.Comun;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Api.Servicios;

/// <summary>
/// Traduce los errores de aplicación lanzados por los servicios a ProblemDetails,
/// manteniendo el contrato HTTP que ya consumen web y móvil.
/// </summary>
public sealed class ManejadorErroresMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ManejadorErroresMiddleware> _registro;
    private readonly OpcionesSesionUnica _opcionesSesion;

    public ManejadorErroresMiddleware(
        RequestDelegate siguiente,
        ILogger<ManejadorErroresMiddleware> registro,
        OpcionesSesionUnica opcionesSesion)
    {
        _siguiente = siguiente;
        _registro = registro;
        _opcionesSesion = opcionesSesion;
    }

    /// <summary>
    /// Ejecuta el siguiente middleware y convierte cualquier excepción en una
    /// respuesta JSON de error con el código HTTP adecuado.
    /// </summary>
    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (ErrorDeAplicacion error)
        {
            IDictionary<string, object?>? extensiones = error is ErrorDeSesionActiva
                ? new Dictionary<string, object?>
                {
                    ["codigo"] = "sesion_activa",
                    ["puedeForzar"] = _opcionesSesion.PermitirForzarCierre
                }
                : null;

            await EscribirAsync(contexto, error.CodigoEstado, error.Titulo, error.Message, extensiones);
        }
        catch (DbUpdateConcurrencyException)
        {
            await EscribirAsync(
                contexto,
                StatusCodes.Status409Conflict,
                "Conflicto",
                "El registro fue modificado por otro usuario. Recargá los datos.");
        }
        catch (Exception excepcion)
        {
            _registro.LogError(excepcion, "Error no controlado al procesar {Ruta}", contexto.Request.Path);

            await EscribirAsync(
                contexto,
                StatusCodes.Status500InternalServerError,
                "Error interno",
                "Ocurrió un error inesperado al procesar la solicitud.");
        }
    }

    /// <summary>Escribe una respuesta ProblemDetails estándar.</summary>
    private static async Task EscribirAsync(
        HttpContext contexto,
        int estado,
        string titulo,
        string detalle,
        IDictionary<string, object?>? extensiones = null)
    {
        if (contexto.Response.HasStarted)
        {
            return;
        }

        contexto.Response.Clear();
        contexto.Response.StatusCode = estado;
        contexto.Response.ContentType = "application/problem+json";

        var problemas = new ProblemDetails
        {
            Status = estado,
            Title = titulo,
            Detail = detalle,
            Instance = contexto.Request.Path
        };

        if (extensiones is not null)
        {
            foreach (var extension in extensiones)
            {
                problemas.Extensions[extension.Key] = extension.Value;
            }
        }

        await contexto.Response.WriteAsJsonAsync(problemas);
    }
}
