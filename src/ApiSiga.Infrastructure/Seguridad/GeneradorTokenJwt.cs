using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ApiSiga.Contracts.Auth;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ApiSiga.Infrastructure.Seguridad;

/// <summary>
/// Genera el token JWT que el cliente envía en cada petición. El token incluye
/// el usuario, su rol, su empresa y los establecimientos a los que tiene acceso,
/// más un identificador de sesión (jti) usado para la sesión única.
/// </summary>
public sealed class GeneradorTokenJwt : IGeneradorTokenJwt
{
    private readonly OpcionesJwt _opciones;

    public GeneradorTokenJwt(IOptions<OpcionesJwt> opciones)
    {
        _opciones = opciones.Value;
    }

    /// <summary>
    /// Crea el token firmado y arma la respuesta de inicio de sesión con los
    /// datos del usuario.
    /// </summary>
    public RespuestaInicioSesionDto Generar(
        Guid idSesion,
        Usuario usuario,
        string? empresaNombre,
        IReadOnlyList<Guid> establecimientoIds,
        string etiquetaAlcance)
    {
        var ahora = DateTime.UtcNow;
        var expira = ahora.AddMinutes(_opciones.MinutosExpiracion);

        // Claims: datos que viajan dentro del token y que la API puede leer.
        // jti identifica esta sesión concreta; sub y nameidentifier al usuario.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Jti, idSesion.ToString()),
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.Nombre),
            new(ClaimTypes.Email, usuario.Email),
            new(ClaimTypes.Role, usuario.Rol.ToString()),
            new("email", usuario.Email)
        };

        if (usuario.EmpresaId is { } empresaId)
        {
            claims.Add(new Claim("empresa_id", empresaId.ToString()));
        }

        foreach (var establecimientoId in establecimientoIds)
        {
            claims.Add(new Claim("establecimiento_id", establecimientoId.ToString()));
        }

        // Firma HMAC-SHA256 con la clave secreta configurada.
        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.Clave)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _opciones.Emisor,
            audience: _opciones.Audiencia,
            claims: claims,
            notBefore: ahora,
            expires: expira,
            signingCredentials: credenciales);

        var usuarioDto = new UsuarioSesionDto(
            usuario.Id,
            usuario.Nombre,
            usuario.Email,
            usuario.Rol,
            usuario.EmpresaId,
            empresaNombre,
            establecimientoIds,
            etiquetaAlcance);

        return new RespuestaInicioSesionDto(
            new JwtSecurityTokenHandler().WriteToken(token),
            expira,
            usuarioDto);
    }
}
