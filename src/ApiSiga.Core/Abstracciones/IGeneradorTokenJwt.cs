using ApiSiga.Contracts.Auth;
using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Abstracciones;

/// <summary>Emisión del token JWT. La implementación concreta vive en Infrastructure.</summary>
public interface IGeneradorTokenJwt
{
    RespuestaInicioSesionDto Generar(
        Guid idSesion,
        Usuario usuario,
        string? empresaNombre,
        IReadOnlyList<Guid> establecimientoIds,
        string etiquetaAlcance);
}
