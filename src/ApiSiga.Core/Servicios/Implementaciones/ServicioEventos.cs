using ApiSiga.Contracts;
using ApiSiga.Contracts.Eventos;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de eventos de campo y sus fotografías. Reglas clave:
/// el operario solo ve eventos de sus establecimientos, las altas con id del
/// cliente son idempotentes, no se permiten fechas futuras y las fotos se
/// validan por extensión y tipo MIME.
/// </summary>
public sealed class ServicioEventos : IServicioEventos
{
    /// <summary>Extensiones de imagen aceptadas para las fotografías.</summary>
    private static readonly string[] ExtensionesPermitidas =
    [
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp"
    ];

    private readonly IRepositorioEventos _eventos;
    private readonly IRepositorioFotografias _fotografias;
    private readonly IRepositorioCampanas _campanas;
    private readonly IRepositorioTiposEvento _tiposEvento;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;
    private readonly IAlmacenamientoFotos _almacenamiento;

    public ServicioEventos(
        IRepositorioEventos eventos,
        IRepositorioFotografias fotografias,
        IRepositorioCampanas campanas,
        IRepositorioTiposEvento tiposEvento,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario,
        IAlmacenamientoFotos almacenamiento)
    {
        _eventos = eventos;
        _fotografias = fotografias;
        _campanas = campanas;
        _tiposEvento = tiposEvento;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
        _almacenamiento = almacenamiento;
    }

    /// <summary>Lista eventos aplicando filtros y el alcance del operario.</summary>
    public async Task<IReadOnlyList<EventoDto>> ListarAsync(
        Guid? empresaId = null,
        Guid? campanaId = null,
        Guid? potreroId = null,
        Guid? tipoEventoId = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        bool incluirAnulados = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Eventos);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);

        // El operario solo puede listar eventos de sus establecimientos asignados.
        var establecimientos = _usuario.Rol is RolUsuario.OperarioCampo
            ? _usuario.EstablecimientoIds
            : null;

        var eventos = await _eventos.ListarAsync(
            filtro, campanaId, potreroId, tipoEventoId,
            Normalizar(desde), Normalizar(hasta), incluirAnulados,
            establecimientos, cancellationToken);

        return eventos.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un evento validando el alcance del operario.</summary>
    public async Task<EventoDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Eventos);

        var evento = await _eventos.ObtenerPorIdAsync(id, cancellationToken);
        if (evento is null)
        {
            throw new ErrorNoEncontrado("El evento no existe.");
        }

        ExigirAlcanceOperario(evento.CampanaPotrero);

        return Mapeos.ADto(evento);
    }

    /// <summary>
    /// Crea un evento. Si el cliente envía un id propio (trabajo offline), el
    /// reintento devuelve el evento ya guardado en lugar de duplicarlo.
    /// </summary>
    public async Task<EventoDto> CrearAsync(
        CrearEventoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Eventos);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);

        // Idempotencia por identificador de cliente: si el dispositivo reintenta
        // un alta que ya llego al servidor, devolvemos el evento existente.
        if (dto.Id is { } idCliente)
        {
            var existente = await _eventos.ObtenerPorIdAsync(idCliente, cancellationToken);
            if (existente is not null)
            {
                if (existente.EmpresaId != empresaId)
                {
                    throw new ErrorDePermiso("El evento no pertenece a la empresa del usuario.");
                }

                ExigirAlcanceOperario(existente.CampanaPotrero);
                return Mapeos.ADto(existente);
            }
        }

        var campanaPotrero = await ObtenerCampanaPotreroValidaAsync(
            dto.CampanaPotreroId, empresaId, cancellationToken);

        ExigirAlcanceOperario(campanaPotrero);

        var tipoEvento = await ObtenerTipoEventoValidoAsync(
            dto.TipoEventoId, empresaId, cancellationToken);

        var fecha = Normalizar(dto.Fecha);
        if (fecha > DateTime.UtcNow)
        {
            throw new ErrorDeValidacion("La fecha del evento no puede ser futura.");
        }

        var evento = new Evento
        {
            Id = dto.Id ?? Guid.NewGuid(),
            EmpresaId = empresaId,
            CampanaPotreroId = campanaPotrero.Id,
            TipoEventoId = tipoEvento.Id,
            UsuarioId = _usuario.UsuarioId
                ?? throw new ErrorDeAutenticacion("No se pudo identificar al usuario."),
            Fecha = fecha,
            Latitud = dto.Latitud,
            Longitud = dto.Longitud,
            Descripcion = Limpiar(dto.Descripcion),
            Ubicacion = Limpiar(dto.Ubicacion),
            Estado = EstadoEvento.Registrado
        };

        _eventos.Agregar(evento);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        var creado = await _eventos.ObtenerPorIdAsync(evento.Id, cancellationToken);
        return Mapeos.ADto(creado!);
    }

    /// <summary>Actualiza un evento no anulado validando versión y fechas.</summary>
    public async Task<EventoDto> ActualizarAsync(
        Guid id,
        ActualizarEventoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Eventos);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var evento = await _eventos.ObtenerPorIdAsync(id, cancellationToken);
        if (evento is null)
        {
            throw new ErrorNoEncontrado("El evento no existe.");
        }

        if (evento.Estado == EstadoEvento.Anulado)
        {
            throw new ErrorDeConflicto("Un evento anulado no se puede editar.");
        }

        if (evento.Version != dto.Version)
        {
            throw new ErrorDeConflicto("El evento fue modificado por otro usuario. Recargá los datos.");
        }

        ExigirAlcanceOperario(evento.CampanaPotrero);

        var tipoEvento = await ObtenerTipoEventoValidoAsync(
            dto.TipoEventoId, evento.EmpresaId, cancellationToken);

        var fecha = Normalizar(dto.Fecha);
        if (fecha > DateTime.UtcNow)
        {
            throw new ErrorDeValidacion("La fecha del evento no puede ser futura.");
        }

        evento.TipoEventoId = tipoEvento.Id;
        evento.Fecha = fecha;
        evento.Descripcion = Limpiar(dto.Descripcion);
        evento.Ubicacion = Limpiar(dto.Ubicacion);
        evento.Latitud = dto.Latitud;
        evento.Longitud = dto.Longitud;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(evento);
    }

    /// <summary>Anula un evento (baja lógica) guardando el motivo.</summary>
    public async Task AnularAsync(
        Guid id,
        string? motivo,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Eventos);

        var evento = await _eventos.ObtenerPorIdAsync(id, cancellationToken);
        if (evento is null)
        {
            throw new ErrorNoEncontrado("El evento no existe.");
        }

        ExigirAlcanceOperario(evento.CampanaPotrero);

        if (evento.Estado == EstadoEvento.Anulado)
        {
            return;
        }

        evento.Estado = EstadoEvento.Anulado;
        evento.MotivoAnulacion = string.IsNullOrWhiteSpace(motivo)
            ? "Anulado por el usuario."
            : motivo.Trim();

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Guarda una foto asociada a un evento. Valida extensión, tipo MIME y fecha;
    /// el archivo físico lo escribe el almacenamiento.
    /// </summary>
    public async Task<FotografiaDto> AgregarFotografiaAsync(
        Guid eventoId,
        Stream contenido,
        string nombreArchivo,
        string? tipoContenido,
        DateTime? fechaCaptura,
        double? latitud,
        double? longitud,
        Guid? id = null,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Fotos);

        var evento = await _eventos.ObtenerPorIdAsync(eventoId, cancellationToken);
        if (evento is null)
        {
            throw new ErrorNoEncontrado("El evento no existe.");
        }

        if (evento.Estado == EstadoEvento.Anulado)
        {
            throw new ErrorDeConflicto("No se pueden agregar fotos a un evento anulado.");
        }

        ExigirAlcanceOperario(evento.CampanaPotrero);

        // Idempotencia de fotos: el cliente envia el GUID local de la imagen y un
        // reintento devuelve la fotografia ya almacenada en lugar de duplicarla.
        if (id is { } idCliente)
        {
            var existente = await _fotografias.ObtenerAsync(
                eventoId, idCliente, cancellationToken);

            if (existente is not null)
            {
                return Mapeos.ADto(existente);
            }
        }

        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        if (!ExtensionesPermitidas.Contains(extension))
        {
            throw new ErrorDeValidacion("El archivo debe ser una imagen JPG, PNG, WEBP, GIF o BMP.");
        }

        if (!string.IsNullOrWhiteSpace(tipoContenido)
            && !tipoContenido.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            throw new ErrorDeValidacion("El archivo debe ser una imagen.");
        }

        var fecha = Normalizar(fechaCaptura ?? DateTime.UtcNow);
        if (fecha > DateTime.UtcNow)
        {
            throw new ErrorDeValidacion("La fecha de captura no puede ser futura.");
        }

        // El almacenamiento escribe el archivo y devuelve la ruta relativa y el hash.
        var (archivo, hash) = await _almacenamiento.GuardarAsync(
            evento.EmpresaId, evento.Id, contenido, nombreArchivo, cancellationToken);

        var fotografia = new Fotografia
        {
            Id = id ?? Guid.NewGuid(),
            EmpresaId = evento.EmpresaId,
            EventoId = evento.Id,
            UsuarioId = _usuario.UsuarioId
                ?? throw new ErrorDeAutenticacion("No se pudo identificar al usuario."),
            FechaCaptura = fecha,
            Latitud = latitud,
            Longitud = longitud,
            Archivo = archivo,
            Hash = hash,
            Visible = true
        };

        _fotografias.Agregar(fotografia);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(fotografia);
    }

    /// <summary>Oculta una foto (no la borra) indicando el motivo.</summary>
    public async Task<FotografiaDto> OcultarFotografiaAsync(
        Guid eventoId,
        Guid fotografiaId,
        OcultarFotografiaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Fotos);

        if (!Permisos.PuedeOcultarFoto(_usuario.Rol))
        {
            throw new ErrorDePermiso("El rol del usuario no permite ocultar fotografías.");
        }

        var fotografia = await _fotografias.ObtenerAsync(eventoId, fotografiaId, cancellationToken);
        if (fotografia is null)
        {
            throw new ErrorNoEncontrado("La fotografía no existe.");
        }

        if (fotografia.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La fotografía fue modificada por otro usuario. Recargá los datos.");
        }

        if (!fotografia.Visible)
        {
            return Mapeos.ADto(fotografia);
        }

        fotografia.Visible = false;
        fotografia.MotivoOcultamiento = dto.Motivo.Trim();

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(fotografia);
    }

    /// <summary>
    /// Elimina una foto. Para no perder evidencia, en realidad la oculta
    /// (baja lógica); solo el autor o un responsable pueden hacerlo.
    /// </summary>
    public async Task EliminarFotografiaAsync(
        Guid eventoId,
        Guid fotografiaId,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Fotos);

        var fotografia = await _fotografias.ObtenerAsync(eventoId, fotografiaId, cancellationToken);
        if (fotografia is null)
        {
            throw new ErrorNoEncontrado("La fotografía no existe.");
        }

        var esPropietario = fotografia.UsuarioId == _usuario.UsuarioId;
        if (!esPropietario && !Permisos.PuedeOcultarFoto(_usuario.Rol))
        {
            throw new ErrorDePermiso("Solo el autor o un responsable pueden eliminar la fotografía.");
        }

        if (!fotografia.Visible)
        {
            return;
        }

        fotografia.Visible = false;
        fotografia.MotivoOcultamiento = "Baja lógica solicitada por el usuario.";

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>Abre el archivo de una foto para descargarlo, respetando visibilidad.</summary>
    public async Task<Stream?> AbrirFotografiaAsync(
        Guid eventoId,
        Guid fotografiaId,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Fotos);

        var fotografia = await _fotografias.ObtenerAsync(eventoId, fotografiaId, cancellationToken);
        if (fotografia is null)
        {
            throw new ErrorNoEncontrado("La fotografía no existe.");
        }

        // Una foto oculta solo la pueden ver quienes tienen permiso para ocultarla.
        if (!fotografia.Visible && !Permisos.PuedeOcultarFoto(_usuario.Rol))
        {
            throw new ErrorNoEncontrado("La fotografía no está disponible.");
        }

        var archivo = await _almacenamiento.AbrirAsync(fotografia.Archivo, cancellationToken);
        return archivo ?? throw new ErrorNoEncontrado("El archivo de la fotografía no está disponible.");
    }

    /// <summary>
    /// Busca el potrero de campaña y valida que exista, sea de la empresa y no
    /// esté anulado (ni él ni su campaña).
    /// </summary>
    private async Task<CampanaPotrero> ObtenerCampanaPotreroValidaAsync(
        Guid id,
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var campanaPotrero = await _campanas.ObtenerPotreroPorIdAsync(id, cancellationToken);

        if (campanaPotrero is null || campanaPotrero.EmpresaId != empresaId)
        {
            throw new ErrorNoEncontrado("El potrero de campaña no existe en la empresa.");
        }

        if (campanaPotrero.Estado == EstadoCampana.Anulada
            || campanaPotrero.Campana.Estado == EstadoCampana.Anulada)
        {
            throw new ErrorDeConflicto("El potrero de campaña está anulado.");
        }

        return campanaPotrero;
    }

    /// <summary>Busca el tipo de evento y valida que sea de la empresa y esté activo.</summary>
    private async Task<TipoEvento> ObtenerTipoEventoValidoAsync(
        Guid id,
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var tipoEvento = await _tiposEvento.ObtenerPorIdAsync(id, cancellationToken);

        if (tipoEvento is null || tipoEvento.EmpresaId != empresaId)
        {
            throw new ErrorNoEncontrado("El tipo de evento no existe en la empresa.");
        }

        if (!tipoEvento.Activo)
        {
            throw new ErrorDeConflicto("El tipo de evento está inactivo.");
        }

        return tipoEvento;
    }

    /// <summary>
    /// Si el usuario es operario, comprueba que el potrero pertenezca a uno de
    /// sus establecimientos asignados.
    /// </summary>
    private void ExigirAlcanceOperario(CampanaPotrero campanaPotrero)
    {
        if (_usuario.Rol is not RolUsuario.OperarioCampo)
        {
            return;
        }

        if (!_usuario.EstablecimientoIds.Contains(campanaPotrero.Potrero.EstablecimientoId))
        {
            throw new ErrorDePermiso(
                "El potrero no pertenece a los establecimientos asignados al operario.");
        }
    }

    /// <summary>Convierte cualquier fecha a UTC para guardarla de forma uniforme.</summary>
    private static DateTime Normalizar(DateTime fecha) =>
        fecha.Kind switch
        {
            DateTimeKind.Utc => fecha,
            DateTimeKind.Local => fecha.ToUniversalTime(),
            _ => DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
        };

    /// <summary>Versión nullable de <see cref="Normalizar(DateTime)"/>.</summary>
    private static DateTime? Normalizar(DateTime? fecha) =>
        fecha is { } valor ? Normalizar(valor) : null;

    /// <summary>Convierte un texto vacío o solo espacios en null; recorta el resto.</summary>
    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
