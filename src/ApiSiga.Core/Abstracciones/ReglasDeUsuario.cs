using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Excepciones;

namespace ApiSiga.Core.Abstracciones;

/// <summary>
/// Reglas de autorización y multi-empresa reutilizables por todos los handlers.
/// El usuario siempre proviene del token, nunca del cuerpo de la petición.
/// </summary>
public static class ReglasDeUsuario
{
    /// <summary>
    /// Comprueba que el rol actual puede consultar el módulo. Si no puede,
    /// lanza un error 403 (sin permiso).
    /// </summary>
    public static void ExigirAcceso(this IUsuarioActual usuario, ModuloSiga modulo)
    {
        if (!Permisos.PuedeVer(usuario.Rol, modulo))
        {
            throw new ErrorDePermiso("El rol del usuario no permite esta operación.");
        }
    }

    /// <summary>
    /// Comprueba que el rol actual puede crear/modificar el módulo. Si no puede,
    /// lanza un error 403 (sin permiso).
    /// </summary>
    public static void ExigirGestion(this IUsuarioActual usuario, ModuloSiga modulo)
    {
        if (!Permisos.PuedeGestionar(usuario.Rol, modulo))
        {
            throw new ErrorDePermiso("El rol del usuario no permite esta operación.");
        }
    }

    /// <summary>
    /// La empresa del token manda. Solo el administrador general (sin empresa)
    /// puede indicarla en el cuerpo del comando.
    /// </summary>
    public static Guid ResolverEmpresa(this IUsuarioActual usuario, Guid? empresaSolicitada)
    {
        return usuario.EmpresaId
               ?? empresaSolicitada
               ?? throw new ErrorDeValidacion("Debe indicar la empresa.");
    }

    /// <summary>
    /// Filtro opcional para los listados. Si el usuario tiene empresa en el token,
    /// ese valor manda y el parámetro de la petición se ignora. Solo el
    /// administrador general puede filtrar por una empresa concreta.
    /// </summary>
    public static Guid? ResolverEmpresaFiltro(this IUsuarioActual usuario, Guid? empresaSolicitada)
    {
        return usuario.EmpresaId ?? empresaSolicitada;
    }
}
