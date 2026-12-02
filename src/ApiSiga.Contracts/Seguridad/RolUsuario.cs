// ============================================================================
// Roles de usuario del sistema. Cada usuario tiene exactamente un rol, y ese
// rol determina qué puede ver, gestionar y ejecutar.
// ============================================================================

namespace ApiSiga.Contracts.Seguridad;

/// <summary>
/// Roles disponibles. De mayor a menor alcance:
/// administrador general (todo), administrador de empresa (su empresa),
/// ingeniero agrónomo (planifica), operario de campo (ejecuta) y contratista
/// (solo las tareas que tiene asignadas).
/// </summary>
public enum RolUsuario
{
    AdministradorGeneral,
    AdministradorEmpresa,
    IngenieroAgronomo,
    OperarioCampo,
    Contratista
}

/// <summary>Utilidades para mostrar el rol con un texto legible en la interfaz.</summary>
public static class RolUsuarioExtensiones
{
    /// <summary>Devuelve el nombre del rol listo para mostrar al usuario.</summary>
    public static string NombreVisible(this RolUsuario rol) => rol switch
    {
        RolUsuario.AdministradorGeneral => "Administrador general",
        RolUsuario.AdministradorEmpresa => "Administrador de empresa",
        RolUsuario.IngenieroAgronomo => "Ingeniero agronomo",
        RolUsuario.OperarioCampo => "Operario de campo",
        RolUsuario.Contratista => "Contratista",
        _ => rol.ToString()
    };
}
