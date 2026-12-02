using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Comun;

/// <summary>
/// Reglas de alta y edición de usuarios. La empresa del token siempre manda y
/// un administrador de empresa nunca puede salir de su propio ámbito.
/// </summary>
internal static class ReglasDeUsuarios
{
    /// <summary>
    /// Determina la empresa del usuario. El administrador general no tiene empresa;
    /// el resto la toma del token y solo el administrador general puede indicarla.
    /// </summary>
    public static Guid? ResolverEmpresa(
        IUsuarioActual usuario,
        RolUsuario rol,
        Guid? empresaSolicitada)
    {
        if (rol is RolUsuario.AdministradorGeneral)
        {
            return null;
        }

        return usuario.EmpresaId
               ?? empresaSolicitada
               ?? throw new ErrorDeValidacion("Debe indicar la empresa del usuario.");
    }

    /// <summary>
    /// Valida que el rol exista y que el usuario actual esté autorizado a
    /// asignarlo (el administrador de empresa solo puede asignar roles operativos).
    /// </summary>
    public static void ExigirRolAsignable(IUsuarioActual usuario, RolUsuario rol)
    {
        if (!Enum.IsDefined(rol))
        {
            throw new ErrorDeValidacion("El rol indicado no es válido.");
        }

        if (!Permisos.PuedeAsignarRol(usuario.Rol, rol))
        {
            throw new ErrorDePermiso("Un administrador de empresa no puede asignar ese rol.");
        }
    }

    /// <summary>
    /// Valida que el usuario actual pueda gestionar (editar/desactivar) a otro
    /// usuario. El administrador general puede gestionar a cualquiera; el de
    /// empresa solo a usuarios de su propia empresa con rol operativo.
    /// </summary>
    public static void ExigirPuedeGestionarUsuario(IUsuarioActual usuario, Usuario objetivo)
    {
        if (usuario.Rol is RolUsuario.AdministradorGeneral)
        {
            return;
        }

        if (objetivo.EmpresaId != usuario.EmpresaId)
        {
            throw new ErrorNoEncontrado("El usuario no existe.");
        }

        if (!Permisos.PuedeGestionarUsuario(usuario.Rol, objetivo.Rol))
        {
            throw new ErrorDePermiso("Solo el administrador general puede gestionar a otro administrador.");
        }
    }

    /// <summary>
    /// Comprueba que todos los establecimientos indicados existen, están activos
    /// y pertenecen a la empresa. Devuelve la lista sin duplicados.
    /// </summary>
    public static async Task<List<Guid>> ValidarEstablecimientosAsync(
        IRepositorioEstablecimientos establecimientos,
        Guid empresaId,
        IEnumerable<Guid> establecimientoIds,
        CancellationToken cancellationToken)
    {
        var solicitados = establecimientoIds.Distinct().ToList();
        if (solicitados.Count == 0)
        {
            return solicitados;
        }

        var validos = await establecimientos.FiltrarActivosDeEmpresaAsync(
            solicitados, empresaId, cancellationToken);

        if (validos.Count != solicitados.Count)
        {
            throw new ErrorDeValidacion(
                "Uno o más establecimientos no pertenecen a la empresa del usuario o están inactivos.");
        }

        return solicitados;
    }

    /// <summary>Comprueba que la empresa exista y esté activa (si se indicó una).</summary>
    public static async Task ExigirEmpresaActivaAsync(
        IRepositorioEmpresas empresas,
        Guid? empresaId,
        CancellationToken cancellationToken)
    {
        if (empresaId is not { } id)
        {
            return;
        }

        var empresa = await empresas.ObtenerPorIdAsync(id, cancellationToken);
        if (empresa is null || !empresa.Activo)
        {
            throw new ErrorDeValidacion("La empresa no existe o está inactiva.");
        }
    }

    /// <summary>
    /// Impide desactivar o degradar al último administrador general activo,
    /// para que nunca quede el sistema sin quien lo administre.
    /// </summary>
    public static async Task ExigirNoEsUltimoAdministradorGeneralAsync(
        IRepositorioUsuarios usuarios,
        Usuario usuario,
        CancellationToken cancellationToken)
    {
        if (usuario.Rol is not RolUsuario.AdministradorGeneral || !usuario.Activo)
        {
            return;
        }

        var otros = await usuarios.ContarAdministradoresGeneralesActivosAsync(
            usuario.Id, cancellationToken);

        if (otros == 0)
        {
            throw new ErrorDeConflicto("Debe existir al menos un administrador general activo.");
        }
    }
}
