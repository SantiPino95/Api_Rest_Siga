using ApiSiga.Contracts.Seguridad;
using ApiSiga.Contracts.Usuarios;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;
using ApiSiga.Core.Servicios.Comun;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de usuarios. Además de crear y editar cuentas, mantiene
/// sincronizados los contratistas, los alcances por establecimiento y cierra
/// la sesión cuando cambian los permisos.
/// </summary>
public sealed class ServicioUsuarios : IServicioUsuarios
{
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IRepositorioSesiones _sesiones;
    private readonly IRepositorioContratistas _contratistas;
    private readonly IRepositorioEstablecimientos _establecimientos;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IServicioHashContrasena _hash;
    private readonly IUsuarioActual _usuario;

    public ServicioUsuarios(
        IRepositorioUsuarios usuarios,
        IRepositorioSesiones sesiones,
        IRepositorioContratistas contratistas,
        IRepositorioEstablecimientos establecimientos,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IServicioHashContrasena hash,
        IUsuarioActual usuario)
    {
        _usuarios = usuarios;
        _sesiones = sesiones;
        _contratistas = contratistas;
        _establecimientos = establecimientos;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _hash = hash;
        _usuario = usuario;
    }

    /// <summary>Lista los usuarios visibles, ordenados por empresa y nombre.</summary>
    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Usuarios);

        var filtroEmpresa = _usuario.ResolverEmpresaFiltro(empresaId);
        var usuarios = await _usuarios.ListarAsync(
            filtroEmpresa, incluirInactivos, cancellationToken);

        return usuarios
            .OrderBy(u => u.Empresa?.Nombre ?? string.Empty)
            .ThenBy(u => u.Nombre)
            .Select(Mapeos.ADto)
            .ToList();
    }

    /// <summary>Obtiene un usuario con detalle o lanza 404.</summary>
    public async Task<UsuarioDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Usuarios);

        var usuario = await _usuarios.ObtenerPorIdAsync(id, conDetalle: true, cancellationToken);

        return usuario is null
            ? throw new ErrorNoEncontrado("El usuario no existe.")
            : Mapeos.ADto(usuario);
    }

    /// <summary>
    /// Crea un usuario. Valida el rol, la empresa, el correo único, los
    /// establecimientos y, si es contratista, crea el registro vinculado.
    /// </summary>
    public async Task<UsuarioDto> CrearAsync(
        CrearUsuarioDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Usuarios);

        var rol = dto.Rol ?? throw new ErrorDeValidacion("Debe indicar el rol del usuario.");

        ReglasDeUsuarios.ExigirRolAsignable(_usuario, rol);

        var empresaId = ReglasDeUsuarios.ResolverEmpresa(_usuario, rol, dto.EmpresaId);
        await ReglasDeUsuarios.ExigirEmpresaActivaAsync(_empresas, empresaId, cancellationToken);

        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _usuarios.ExisteEmailAsync(email, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un usuario con ese correo.");
        }

        var establecimientos = empresaId is { } idEmpresa
            ? await ReglasDeUsuarios.ValidarEstablecimientosAsync(
                _establecimientos, idEmpresa, dto.EstablecimientoIds, cancellationToken)
            : new List<Guid>();

        // Un operario de campo necesita al menos un establecimiento para trabajar.
        if (rol is RolUsuario.OperarioCampo && establecimientos.Count == 0)
        {
            throw new ErrorDeValidacion(
                "Un operario de campo debe tener al menos un establecimiento asignado.");
        }

        if (rol is not RolUsuario.AdministradorGeneral
            && establecimientos.Count > 0
            && empresaId is null)
        {
            throw new ErrorDeValidacion("Un usuario sin empresa no puede tener establecimientos.");
        }

        var usuario = new Usuario
        {
            Nombre = dto.Nombre.Trim(),
            Email = email,
            HashContrasena = _hash.Hashear(dto.Contrasena),
            Rol = rol,
            EmpresaId = empresaId,
            Activo = true
        };

        _usuarios.Agregar(usuario);

        if (empresaId is { } empresaUsuario)
        {
            // Alcance de empresa completa.
            usuario.Alcances.Add(new UsuarioAlcance
            {
                UsuarioId = usuario.Id,
                EmpresaId = empresaUsuario
            });

            // Un alcance por cada establecimiento asignado.
            foreach (var establecimientoId in establecimientos)
            {
                usuario.Alcances.Add(new UsuarioAlcance
                {
                    UsuarioId = usuario.Id,
                    EmpresaId = empresaUsuario,
                    EstablecimientoId = establecimientoId
                });
            }
        }

        // Si es contratista, se crea/vincula automáticamente su registro.
        if (rol is RolUsuario.Contratista && empresaId is { } empresaContratista)
        {
            await VincularContratistaAsync(empresaContratista, usuario, cancellationToken);
        }

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        var creado = await _usuarios.ObtenerPorIdAsync(
            usuario.Id, conDetalle: true, cancellationToken);

        return Mapeos.ADto(creado!);
    }

    /// <summary>
    /// Actualiza un usuario. Recalcula alcances, sincroniza el contratista y,
    /// si cambian rol/empresa/estado/establecimientos, cierra su sesión.
    /// </summary>
    public async Task<UsuarioDto> ActualizarAsync(
        Guid id,
        ActualizarUsuarioDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Usuarios);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var usuario = await _usuarios.ObtenerParaEdicionAsync(id, cancellationToken);

        if (usuario is null)
        {
            throw new ErrorNoEncontrado("El usuario no existe.");
        }

        ReglasDeUsuarios.ExigirPuedeGestionarUsuario(_usuario, usuario);

        if (usuario.Version != dto.Version)
        {
            throw new ErrorDeConflicto("El usuario fue modificado por otro usuario. Recargá los datos.");
        }

        var rol = dto.Rol ?? throw new ErrorDeValidacion("Debe indicar el rol del usuario.");
        ReglasDeUsuarios.ExigirRolAsignable(_usuario, rol);

        // Nadie puede desactivarse a sí mismo.
        if (!dto.Activo && usuario.Id == _usuario.UsuarioId)
        {
            throw new ErrorDeConflicto("No podés desactivar tu propio usuario.");
        }

        // No se puede dejar el sistema sin administrador general activo.
        if (usuario.Rol is RolUsuario.AdministradorGeneral
            && (rol is not RolUsuario.AdministradorGeneral || !dto.Activo))
        {
            await ReglasDeUsuarios.ExigirNoEsUltimoAdministradorGeneralAsync(
                _usuarios, usuario, cancellationToken);
        }

        var empresaId = ReglasDeUsuarios.ResolverEmpresa(_usuario, rol, dto.EmpresaId);
        await ReglasDeUsuarios.ExigirEmpresaActivaAsync(_empresas, empresaId, cancellationToken);

        var establecimientos = empresaId is { } idEmpresa
            ? await ReglasDeUsuarios.ValidarEstablecimientosAsync(
                _establecimientos, idEmpresa, dto.EstablecimientoIds, cancellationToken)
            : new List<Guid>();

        if (rol is RolUsuario.OperarioCampo && establecimientos.Count == 0)
        {
            throw new ErrorDeValidacion(
                "Un operario de campo debe tener al menos un establecimiento asignado.");
        }

        var nombre = dto.Nombre.Trim();

        // Se comparan los alcances actuales con los nuevos para saber si cambian permisos.
        var establecimientosActuales = usuario.Alcances
            .Where(a => a.EmpresaId == empresaId && a.EstablecimientoId is not null)
            .Select(a => a.EstablecimientoId!.Value)
            .OrderBy(id => id)
            .ToList();
        var cambianPermisos =
            usuario.Rol != rol
            || usuario.EmpresaId != empresaId
            || !dto.Activo
            || !establecimientosActuales.SequenceEqual(establecimientos.OrderBy(id => id));

        await AjustarContratistaAsync(usuario, nombre, rol, empresaId, cancellationToken);

        usuario.Nombre = nombre;
        usuario.Rol = rol;
        usuario.Activo = dto.Activo;
        usuario.EmpresaId = empresaId;

        AjustarAlcances(usuario, empresaId, establecimientos);

        // El token guarda rol y alcances: si cambiaron, obliga a reingresar para
        // que los claims vuelvan a coincidir con los permisos actuales.
        if (cambianPermisos)
        {
            await CerrarSesionAsync(usuario.Id, cancellationToken);
        }

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        var actualizado = await _usuarios.ObtenerPorIdAsync(
            usuario.Id, conDetalle: true, cancellationToken);

        return Mapeos.ADto(actualizado!);
    }

    /// <summary>Desactiva un usuario (baja lógica) y cierra su sesión.</summary>
    public async Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Usuarios);

        var usuario = await _usuarios.ObtenerParaEdicionAsync(id, cancellationToken);

        if (usuario is null)
        {
            throw new ErrorNoEncontrado("El usuario no existe.");
        }

        ReglasDeUsuarios.ExigirPuedeGestionarUsuario(_usuario, usuario);

        if (!usuario.Activo)
        {
            return;
        }

        if (usuario.Id == _usuario.UsuarioId)
        {
            throw new ErrorDeConflicto("No podés desactivar tu propio usuario.");
        }

        await ReglasDeUsuarios.ExigirNoEsUltimoAdministradorGeneralAsync(
            _usuarios, usuario, cancellationToken);

        usuario.Activo = false;
        await CerrarSesionAsync(usuario.Id, cancellationToken);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>Cambia la contraseña de un usuario y cierra su sesión.</summary>
    public async Task<UsuarioDto> CambiarContrasenaAsync(
        Guid id,
        CambiarContrasenaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Usuarios);

        var usuario = await _usuarios.ObtenerParaEdicionAsync(id, cancellationToken);

        if (usuario is null)
        {
            throw new ErrorNoEncontrado("El usuario no existe.");
        }

        ReglasDeUsuarios.ExigirPuedeGestionarUsuario(_usuario, usuario);

        usuario.HashContrasena = _hash.Hashear(dto.Contrasena);

        await CerrarSesionAsync(usuario.Id, cancellationToken);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        var actualizado = await _usuarios.ObtenerPorIdAsync(
            usuario.Id, conDetalle: true, cancellationToken);

        return Mapeos.ADto(actualizado!);
    }

    /// <summary>Elimina la sesión activa de un usuario, si tiene una.</summary>
    private async Task CerrarSesionAsync(
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        var sesion = await _sesiones.ObtenerPorUsuarioAsync(usuarioId, cancellationToken);

        if (sesion is not null)
        {
            _sesiones.Eliminar(sesion);
        }
    }

    /// <summary>
    /// Deja los alcances del usuario exactamente como la lista deseada:
    /// un alcance de empresa completa y uno por cada establecimiento.
    /// </summary>
    private void AjustarAlcances(
        Usuario usuario,
        Guid? empresaId,
        List<Guid> establecimientos)
    {
        var deseados = new List<(Guid EmpresaId, Guid? EstablecimientoId)>();
        if (empresaId is { } idEmpresa)
        {
            deseados.Add((idEmpresa, null));
            deseados.AddRange(establecimientos.Select(e => (idEmpresa, (Guid?)e)));
        }

        // Se eliminan los alcances que ya no corresponden.
        foreach (var alcance in usuario.Alcances.ToList())
        {
            var sigue = deseados.Any(d =>
                d.EmpresaId == alcance.EmpresaId
                && d.EstablecimientoId == alcance.EstablecimientoId);

            if (!sigue)
            {
                usuario.Alcances.Remove(alcance);
                _usuarios.EliminarAlcance(alcance);
            }
        }

        // Se agregan los alcances que faltan.
        foreach (var deseado in deseados)
        {
            var existe = usuario.Alcances.Any(a =>
                a.EmpresaId == deseado.EmpresaId
                && a.EstablecimientoId == deseado.EstablecimientoId);

            if (!existe)
            {
                var alcance = new UsuarioAlcance
                {
                    UsuarioId = usuario.Id,
                    EmpresaId = deseado.EmpresaId,
                    EstablecimientoId = deseado.EstablecimientoId
                };

                usuario.Alcances.Add(alcance);
                _usuarios.AgregarAlcance(alcance);
            }
        }
    }

    /// <summary>
    /// Mantiene sincronizado el registro de contratista cuando el usuario tiene
    /// (o deja de tener) el rol Contratista.
    /// </summary>
    private async Task AjustarContratistaAsync(
        Usuario usuario,
        string nombre,
        RolUsuario rol,
        Guid? empresaId,
        CancellationToken cancellationToken)
    {
        var vinculado = await _contratistas.ObtenerPorUsuarioAsync(
            usuario.Id, cancellationToken);

        // Si deja de ser contratista o no tiene empresa, se desvincula.
        if (rol is not RolUsuario.Contratista || empresaId is not { } idEmpresa)
        {
            if (vinculado is not null)
            {
                vinculado.UsuarioId = null;
            }

            return;
        }

        // Ya está vinculado en la misma empresa: solo se actualiza el nombre si se puede.
        if (vinculado is not null && vinculado.EmpresaId == idEmpresa)
        {
            if (vinculado.Nombre != nombre)
            {
                var nombreOcupado = await _contratistas.ExisteNombreAsync(
                    idEmpresa, nombre, vinculado.Id, cancellationToken);

                if (!nombreOcupado)
                {
                    vinculado.Nombre = nombre;
                }
            }

            return;
        }

        // Busca un contratista con el mismo nombre para reutilizarlo o vinculario.
        var existente = await _contratistas.ObtenerPorNombreAsync(
            idEmpresa, nombre, cancellationToken);

        if (existente is not null
            && existente.UsuarioId is not null
            && existente.UsuarioId != usuario.Id)
        {
            throw new ErrorDeConflicto(
                "Ya existe un contratista con ese nombre vinculado a otro usuario.");
        }

        if (vinculado is not null)
        {
            // Se desvincula antes de vincular el nuevo registro para no chocar con el índice único.
            vinculado.UsuarioId = null;
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        }

        if (existente is null)
        {
            _contratistas.Agregar(new Contratista
            {
                EmpresaId = idEmpresa,
                Nombre = nombre,
                UsuarioId = usuario.Id,
                Activo = true
            });

            return;
        }

        existente.UsuarioId = usuario.Id;
    }

    /// <summary>
    /// Al crear un usuario contratista, crea el contratista o lo vincula si ya
    /// existe uno con el mismo nombre.
    /// </summary>
    private async Task VincularContratistaAsync(
        Guid empresaId,
        Usuario usuario,
        CancellationToken cancellationToken)
    {
        var contratista = await _contratistas.ObtenerPorNombreAsync(
            empresaId, usuario.Nombre, cancellationToken);

        if (contratista is null)
        {
            _contratistas.Agregar(new Contratista
            {
                EmpresaId = empresaId,
                Nombre = usuario.Nombre,
                UsuarioId = usuario.Id,
                Activo = true
            });

            return;
        }

        if (contratista.UsuarioId is not null && contratista.UsuarioId != usuario.Id)
        {
            throw new ErrorDeConflicto(
                "Ya existe un contratista con ese nombre vinculado a otro usuario.");
        }

        contratista.UsuarioId = usuario.Id;
    }
}
