// ============================================================================
// Matriz central de permisos. Concentra en un solo lugar las reglas de "quién
// puede hacer qué según su rol". Tanto la web (para esconder botones) como la
// API (como segunda barrera de seguridad) consultan estas funciones.
// ============================================================================

namespace ApiSiga.Contracts.Seguridad;

/// <summary>
/// Matriz de permisos del documento SIGA v2, seccion 4.1.
/// La web la usa para ocultar opciones; la API la usa como segunda barrera.
/// </summary>
public static class Permisos
{
    /// <summary>
    /// Indica si un rol puede <b>ver/consultar</b> un módulo.
    /// Un rol null (sin sesión) nunca puede ver nada.
    /// </summary>
    public static bool PuedeVer(RolUsuario? rol, ModuloSiga modulo) => modulo switch
    {
        ModuloSiga.Empresas => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Usuarios => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Establecimientos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo,
        ModuloSiga.Potreros => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo,
        ModuloSiga.Cultivos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo,
        ModuloSiga.Campanas => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo,
        ModuloSiga.Eventos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo,
        ModuloSiga.Fotos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo,
        ModuloSiga.Tareas => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo or RolUsuario.Contratista,
        ModuloSiga.Catalogos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo,
        ModuloSiga.Insumos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo,
        ModuloSiga.Maquinaria => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo,
        ModuloSiga.Contratistas => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Reportes => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo,
        ModuloSiga.Auditoria => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        _ => false
    };

    /// <summary>
    /// Indica si un rol puede <b>crear, editar o desactivar</b> datos de un módulo.
    /// Es más restrictivo que <see cref="PuedeVer"/>: por ejemplo, un operario
    /// puede ver potreros pero no gestionarlos.
    /// </summary>
    public static bool PuedeGestionar(RolUsuario? rol, ModuloSiga modulo) => modulo switch
    {
        ModuloSiga.Empresas => rol is RolUsuario.AdministradorGeneral,
        ModuloSiga.Usuarios => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Establecimientos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Potreros => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Cultivos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo,
        ModuloSiga.Campanas => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo,
        ModuloSiga.Eventos => rol is RolUsuario.AdministradorGeneral or RolUsuario.IngenieroAgronomo
            or RolUsuario.OperarioCampo,
        ModuloSiga.Fotos => rol is RolUsuario.AdministradorGeneral or RolUsuario.IngenieroAgronomo
            or RolUsuario.OperarioCampo,
        ModuloSiga.Tareas => rol is RolUsuario.AdministradorEmpresa or RolUsuario.IngenieroAgronomo
            or RolUsuario.OperarioCampo or RolUsuario.Contratista,
        ModuloSiga.Catalogos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa
            or RolUsuario.IngenieroAgronomo,
        ModuloSiga.Insumos => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Maquinaria => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Contratistas => rol is RolUsuario.AdministradorGeneral or RolUsuario.AdministradorEmpresa,
        ModuloSiga.Reportes => false,
        ModuloSiga.Auditoria => false,
        _ => false
    };

    /// <summary>Roles que un administrador de empresa puede asignar a sus usuarios.</summary>
    public static readonly IReadOnlyList<RolUsuario> RolesOperativos =
    [
        RolUsuario.IngenieroAgronomo,
        RolUsuario.OperarioCampo,
        RolUsuario.Contratista
    ];

    /// <summary>
    /// Valida si el rol actual puede asignar el rol nuevo a otro usuario.
    /// El administrador general puede asignar cualquiera; el de empresa solo
    /// los roles operativos.
    /// </summary>
    public static bool PuedeAsignarRol(RolUsuario? rolActual, RolUsuario rolNuevo) => rolActual switch
    {
        RolUsuario.AdministradorGeneral => Enum.IsDefined(rolNuevo),
        RolUsuario.AdministradorEmpresa => RolesOperativos.Contains(rolNuevo),
        _ => false
    };

    /// <summary>Lista de roles que el rol actual puede asignar en la interfaz.</summary>
    public static IReadOnlyList<RolUsuario> RolesAsignables(RolUsuario? rolActual) => rolActual switch
    {
        RolUsuario.AdministradorGeneral => Enum.GetValues<RolUsuario>(),
        RolUsuario.AdministradorEmpresa => RolesOperativos,
        _ => []
    };

    /// <summary>
    /// Indica si el rol actual puede editar o desactivar a un usuario que tiene
    /// el rol indicado (por ejemplo, un administrador de empresa no puede tocar
    /// a otro administrador de empresa).
    /// </summary>
    public static bool PuedeGestionarUsuario(RolUsuario? rolActual, RolUsuario rolObjetivo) =>
        rolActual is RolUsuario.AdministradorGeneral
        || (rolActual is RolUsuario.AdministradorEmpresa && RolesOperativos.Contains(rolObjetivo));

    /// <summary>Solo el ingeniero agrónomo crea tareas.</summary>
    public static bool PuedeCrearTarea(RolUsuario? rol) => rol is RolUsuario.IngenieroAgronomo;

    /// <summary>El administrador de empresa y el ingeniero agrónomo asignan tareas.</summary>
    public static bool PuedeAsignarTarea(RolUsuario? rol) =>
        rol is RolUsuario.AdministradorEmpresa or RolUsuario.IngenieroAgronomo;

    /// <summary>El operario de campo y el contratista ejecutan (realizan) las tareas.</summary>
    public static bool PuedeEjecutarTarea(RolUsuario? rol) =>
        rol is RolUsuario.OperarioCampo or RolUsuario.Contratista;

    /// <summary>El administrador de empresa y el ingeniero agrónomo verifican tareas.</summary>
    public static bool PuedeVerificarTarea(RolUsuario? rol) =>
        rol is RolUsuario.AdministradorEmpresa or RolUsuario.IngenieroAgronomo;

    /// <summary>El ingeniero agrónomo y el operario de campo registran eventos.</summary>
    public static bool PuedeRegistrarEvento(RolUsuario? rol) =>
        rol is RolUsuario.IngenieroAgronomo or RolUsuario.OperarioCampo;

    /// <summary>El administrador de empresa y el ingeniero agrónomo ocultan fotos.</summary>
    public static bool PuedeOcultarFoto(RolUsuario? rol) =>
        rol is RolUsuario.AdministradorEmpresa or RolUsuario.IngenieroAgronomo;
}
