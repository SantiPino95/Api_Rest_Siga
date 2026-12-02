namespace ApiSiga.Infrastructure.Seguridad;

/// <summary>
/// Valores de configuración del token JWT. Se leen de la sección "Jwt" de
/// appsettings.json y se registran con IOptions.
/// </summary>
public sealed class OpcionesJwt
{
    /// <summary>Nombre de la sección de configuración.</summary>
    public const string Seccion = "Jwt";

    /// <summary>Quién emite el token (la propia API).</summary>
    public string Emisor { get; set; } = "ApiSiga";

    /// <summary>Para qué clientes es válido el token.</summary>
    public string Audiencia { get; set; } = "ApiSiga.Clientes";

    /// <summary>Clave secreta usada para firmar y verificar el token.</summary>
    public string Clave { get; set; } = string.Empty;

    /// <summary>Cuántos minutos dura el token antes de vencer.</summary>
    public int MinutosExpiracion { get; set; } = 480;
}
