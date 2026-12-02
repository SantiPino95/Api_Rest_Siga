// ============================================================================
// Módulos funcionales del sistema. Cada módulo es una "sección" de la aplicación
// (Empresas, Usuarios, Potreros, etc.) sobre la que se consultan los permisos.
// La web los usa para mostrar u ocultar opciones del menú.
// ============================================================================

namespace ApiSiga.Contracts.Seguridad;

/// <summary>Secciones funcionales del sistema sobre las que se valida el acceso.</summary>
public enum ModuloSiga
{
    Empresas,
    Usuarios,
    Establecimientos,
    Potreros,
    Cultivos,
    Campanas,
    Eventos,
    Fotos,
    Tareas,
    Catalogos,
    Insumos,
    Maquinaria,
    Contratistas,
    Reportes,
    Auditoria
}
