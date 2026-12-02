using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Servicios.Comun;

/// <summary>
/// Utilidades para armar la información de sesión (establecimientos y etiqueta
/// de alcance) que se devuelve al cliente al iniciar sesión.
/// </summary>
internal static class SesionDeUsuario
{
    /// <summary>Lista los establecimientos asignados al usuario, sin duplicados.</summary>
    public static List<Guid> Establecimientos(Usuario usuario) =>
        usuario.Alcances
            .Where(a => a.EstablecimientoId is not null)
            .Select(a => a.EstablecimientoId!.Value)
            .Distinct()
            .ToList();

    /// <summary>Texto corto que describe el alcance del usuario.</summary>
    public static string EtiquetaAlcance(Usuario usuario) => usuario.Rol switch
    {
        RolUsuario.AdministradorGeneral => "Acceso global",
        RolUsuario.OperarioCampo => "Establecimientos asignados",
        _ => usuario.Empresa?.Nombre ?? "Sin empresa"
    };
}
