using ApiSiga.Contracts.Auth;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;
using ApiSiga.Core.Servicios.Comun;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Autenticación: valida credenciales, aplica la regla de sesión única y emite
/// el token JWT. También permite consultar y cerrar la sesión actual.
/// </summary>
public sealed class ServicioAutenticacion : IServicioAutenticacion
{
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IRepositorioSesiones _sesiones;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IServicioHashContrasena _hash;
    private readonly IGeneradorTokenJwt _generador;
    private readonly IUsuarioActual _usuarioActual;
    private readonly IContextoSesion _contextoSesion;
    private readonly OpcionesSesionUnica _opciones;

    public ServicioAutenticacion(
        IRepositorioUsuarios usuarios,
        IRepositorioSesiones sesiones,
        IUnidadDeTrabajo unidadDeTrabajo,
        IServicioHashContrasena hash,
        IGeneradorTokenJwt generador,
        IUsuarioActual usuarioActual,
        IContextoSesion contextoSesion,
        OpcionesSesionUnica opciones)
    {
        _usuarios = usuarios;
        _sesiones = sesiones;
        _unidadDeTrabajo = unidadDeTrabajo;
        _hash = hash;
        _generador = generador;
        _usuarioActual = usuarioActual;
        _contextoSesion = contextoSesion;
        _opciones = opciones;
    }

    /// <summary>
    /// Inicia sesión: busca al usuario por correo, verifica la contraseña,
    /// controla que no haya otra sesión vigente y genera el token.
    /// </summary>
    public async Task<RespuestaInicioSesionDto> IniciarSesionAsync(
        IniciarSesionDto dto,
        CancellationToken cancellationToken = default)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        var usuario = await _usuarios.ObtenerPorEmailAsync(email, cancellationToken);

        // No se distingue entre "no existe" y "contraseña incorrecta" por seguridad.
        if (usuario is null || !_hash.Verificar(dto.Contrasena, usuario.HashContrasena))
        {
            throw new ErrorDeAutenticacion("Correo o contraseña incorrectos.");
        }

        if (!usuario.Activo)
        {
            throw new ErrorDeAutenticacion("El usuario está inactivo.");
        }

        var ahora = DateTime.UtcNow;
        var sesion = await _sesiones.ObtenerPorUsuarioAsync(usuario.Id, cancellationToken);
        var haySesionVigente = sesion is not null && sesion.ExpiraUtc > ahora;

        // El cliente pidió forzar el cierre pero el servidor lo tiene deshabilitado.
        if (haySesionVigente && dto.ForzarCierreSesion && !_opciones.PermitirForzarCierre)
        {
            throw new ErrorDeSesionActiva(
                "El servidor no permite cerrar forzosamente la sesión activa.");
        }

        // En modo Bloquear, si ya hay sesión y no se pidió forzar, se rechaza.
        if (haySesionVigente
            && !dto.ForzarCierreSesion
            && _opciones.Modo == ModoSesionUnica.Bloquear)
        {
            throw new ErrorDeSesionActiva(
                "La cuenta ya tiene una sesión activa en otro dispositivo. "
                + "Cerrá esa sesión antes de ingresar o confirmá el cierre forzado.");
        }

        // Se genera el token con los datos del usuario y de su alcance.
        var idSesion = Guid.NewGuid();
        var respuesta = _generador.Generar(
            idSesion,
            usuario,
            usuario.Empresa?.Nombre,
            SesionDeUsuario.Establecimientos(usuario),
            SesionDeUsuario.EtiquetaAlcance(usuario));

        RegistrarSesion(sesion, usuario.Id, idSesion, respuesta.Expira, ahora);

        try
        {
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        }
        catch (ErrorDeConflicto) when (dto.ForzarCierreSesion
                                      || _opciones.Modo == ModoSesionUnica.Reemplazar)
        {
            // Otro login grabó la sesión en paralelo. Se recarga y se vuelve a
            // registrar: en este modo la última sesión es la que debe quedar.
            _unidadDeTrabajo.DescartarCambios();
            sesion = await _sesiones.ObtenerPorUsuarioAsync(usuario.Id, cancellationToken);
            RegistrarSesion(sesion, usuario.Id, idSesion, respuesta.Expira, DateTime.UtcNow);
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
        }

        return respuesta;
    }

    /// <summary>Devuelve el perfil del usuario autenticado en la petición actual.</summary>
    public async Task<UsuarioSesionDto> ObtenerSesionActualAsync(
        CancellationToken cancellationToken = default)
    {
        if (_usuarioActual.UsuarioId is not { } usuarioId)
        {
            throw new ErrorDeAutenticacion("Credenciales inválidas.");
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, conDetalle: true, cancellationToken);

        if (usuario is null)
        {
            throw new ErrorNoEncontrado("El usuario del token ya no existe.");
        }

        return new UsuarioSesionDto(
            usuario.Id,
            usuario.Nombre,
            usuario.Email,
            usuario.Rol,
            usuario.EmpresaId,
            usuario.Empresa?.Nombre,
            SesionDeUsuario.Establecimientos(usuario),
            SesionDeUsuario.EtiquetaAlcance(usuario));
    }

    /// <summary>Cierra la sesión asociada al token actual. Es idempotente.</summary>
    public async Task CerrarSesionAsync(CancellationToken cancellationToken = default)
    {
        if (_usuarioActual.UsuarioId is not { } usuarioId
            || _usuarioActual.SesionId is not { } tokenId)
        {
            throw new ErrorDeAutenticacion("Credenciales inválidas.");
        }

        var sesion = await _sesiones.ObtenerPorUsuarioAsync(usuarioId, cancellationToken);

        // Idempotente: si otro dispositivo ya reemplazó la sesión, no se toca.
        if (sesion is null || sesion.TokenId != tokenId)
        {
            return;
        }

        _sesiones.Eliminar(sesion);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Crea o actualiza la fila de sesión del usuario con el token recién emitido
    /// y los datos de la petición (IP y agente de usuario).
    /// </summary>
    private void RegistrarSesion(
        SesionUsuario? sesion,
        Guid usuarioId,
        Guid tokenId,
        DateTime expiraUtc,
        DateTime ahoraUtc)
    {
        if (sesion is null)
        {
            _sesiones.Agregar(new SesionUsuario
            {
                UsuarioId = usuarioId,
                TokenId = tokenId,
                IniciadaUtc = ahoraUtc,
                ExpiraUtc = expiraUtc,
                DireccionIp = _contextoSesion.DireccionIp,
                AgenteUsuario = _contextoSesion.AgenteUsuario
            });
            return;
        }

        sesion.TokenId = tokenId;
        sesion.IniciadaUtc = ahoraUtc;
        sesion.ExpiraUtc = expiraUtc;
        sesion.DireccionIp = _contextoSesion.DireccionIp;
        sesion.AgenteUsuario = _contextoSesion.AgenteUsuario;
    }
}
