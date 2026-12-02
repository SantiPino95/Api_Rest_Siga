namespace ApiSiga.Core.Servicios.Comun;

/// <summary>
/// Configuración de la regla de "una sola sesión por usuario" (sección
/// "SesionUnica" del archivo de configuración).
/// </summary>
public sealed class OpcionesSesionUnica
{
    /// <summary>Nombre de la sección de configuración que se enlaza con esta clase.</summary>
    public const string Seccion = "SesionUnica";

    /// <summary>
    /// <see cref="ModoSesionUnica.Bloquear"/> rechaza un segundo login mientras haya
    /// una sesión vigente. <see cref="ModoSesionUnica.Reemplazar"/> la reemplaza
    /// automáticamente (útil en pruebas y en clientes que no piden confirmación).
    /// </summary>
    public ModoSesionUnica Modo { get; set; } = ModoSesionUnica.Bloquear;

    /// <summary>Permite que el login indique <c>ForzarCierreSesion</c>.</summary>
    public bool PermitirForzarCierre { get; set; } = true;
}

/// <summary>Comportamiento ante un segundo inicio de sesión del mismo usuario.</summary>
public enum ModoSesionUnica
{
    /// <summary>Rechaza el nuevo login si ya hay una sesión activa.</summary>
    Bloquear,

    /// <summary>Reemplaza la sesión anterior por la nueva.</summary>
    Reemplazar
}
