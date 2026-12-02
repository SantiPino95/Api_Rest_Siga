using ApiSiga.Contracts;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Contracts.Tareas;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de tareas. Implementa la máquina de estados:
/// Planificada → Asignada → Realizada → Verificada, con anulación posible
/// mientras no esté verificada. Además calcula el costo con los recursos usados.
/// </summary>
public sealed class ServicioTareas : IServicioTareas
{
    private readonly IRepositorioTareas _tareas;
    private readonly IRepositorioCampanas _campanas;
    private readonly IRepositorioTiposTarea _tiposTarea;
    private readonly IRepositorioEventos _eventos;
    private readonly IRepositorioInsumos _insumos;
    private readonly IRepositorioMaquinaria _maquinarias;
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IRepositorioContratistas _contratistas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioTareas(
        IRepositorioTareas tareas,
        IRepositorioCampanas campanas,
        IRepositorioTiposTarea tiposTarea,
        IRepositorioEventos eventos,
        IRepositorioInsumos insumos,
        IRepositorioMaquinaria maquinarias,
        IRepositorioUsuarios usuarios,
        IRepositorioContratistas contratistas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _tareas = tareas;
        _campanas = campanas;
        _tiposTarea = tiposTarea;
        _eventos = eventos;
        _insumos = insumos;
        _maquinarias = maquinarias;
        _usuarios = usuarios;
        _contratistas = contratistas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>
    /// Lista tareas. El contratista solo ve las tareas que tiene asignadas;
    /// el resto puede filtrar por un ejecutor concreto.
    /// </summary>
    public async Task<IReadOnlyList<TareaDto>> ListarAsync(
        Guid? empresaId = null,
        Guid? campanaId = null,
        Guid? potreroId = null,
        EstadoTarea? estado = null,
        Guid? ejecutorId = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        bool incluirAnuladas = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);

        Guid? ejecutorUsuarioId = null;
        Guid? ejecutorContratistaId = null;

        if (_usuario.Rol is RolUsuario.Contratista)
        {
            // El contratista queda limitado a su propio registro.
            var contratista = await ObtenerContratistaActualAsync(cancellationToken);
            if (contratista is null)
            {
                return [];
            }

            ejecutorContratistaId = contratista.Id;
        }
        else if (ejecutorId is { } idEjecutor)
        {
            ejecutorUsuarioId = idEjecutor;
        }

        var tareas = await _tareas.ListarAsync(
            filtro, campanaId, potreroId, estado, ejecutorUsuarioId, ejecutorContratistaId,
            Normalizar(desde), Normalizar(hasta), incluirAnuladas, cancellationToken);

        return tareas.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene una tarea validando el alcance del contratista.</summary>
    public async Task<TareaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        var tarea = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        if (tarea is null)
        {
            throw new ErrorNoEncontrado("La tarea no existe.");
        }

        await ExigirAlcanceContratistaAsync(tarea, cancellationToken);

        return Mapeos.ADto(tarea);
    }

    /// <summary>Crea una tarea en estado Planificada (solo el ingeniero agrónomo).</summary>
    public async Task<TareaDto> CrearAsync(
        CrearTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        if (!Permisos.PuedeCrearTarea(_usuario.Rol))
        {
            throw new ErrorDePermiso("Solo el ingeniero agrónomo puede crear tareas.");
        }

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);
        var campanaPotrero = await ObtenerCampanaPotreroValidaAsync(
            dto.CampanaPotreroId, empresaId, cancellationToken);

        var tipoTarea = await ObtenerTipoTareaValidoAsync(
            dto.TipoTareaId, empresaId, cancellationToken);

        // Si la tarea nace de un evento, se valida que sea válido y del mismo potrero.
        if (dto.EventoId is { } eventoId)
        {
            var evento = await _eventos.ObtenerPorIdAsync(eventoId, cancellationToken);

            if (evento is null || evento.EmpresaId != empresaId)
            {
                throw new ErrorNoEncontrado("El evento no existe en la empresa.");
            }

            if (evento.Estado == EstadoEvento.Anulado)
            {
                throw new ErrorDeConflicto("No se puede originar una tarea en un evento anulado.");
            }

            if (evento.CampanaPotreroId != campanaPotrero.Id)
            {
                throw new ErrorDeValidacion("El evento no pertenece al potrero de campaña indicado.");
            }
        }

        var tarea = new Tarea
        {
            EmpresaId = empresaId,
            CampanaPotreroId = campanaPotrero.Id,
            EventoId = dto.EventoId,
            TipoTareaId = tipoTarea.Id,
            Descripcion = Limpiar(dto.Descripcion),
            FechaPlanificada = Normalizar(dto.FechaPlanificada),
            CreadaPorUsuarioId = _usuario.UsuarioId
                ?? throw new ErrorDeAutenticacion("No se pudo identificar al usuario."),
            Estado = EstadoTarea.Planificada
        };

        _tareas.Agregar(tarea);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        _unidadDeTrabajo.DescartarCambios();
        var creada = await _tareas.ObtenerPorIdAsync(tarea.Id, cancellationToken);
        return Mapeos.ADto(creada!);
    }

    /// <summary>Edita una tarea solo mientras siga Planificada o Asignada.</summary>
    public async Task<TareaDto> ActualizarAsync(
        Guid id,
        ActualizarTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        if (!Permisos.PuedeAsignarTarea(_usuario.Rol))
        {
            throw new ErrorDePermiso("El rol del usuario no permite editar tareas.");
        }

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var tarea = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        if (tarea is null)
        {
            throw new ErrorNoEncontrado("La tarea no existe.");
        }

        if (tarea.Estado is EstadoTarea.Realizada or EstadoTarea.Verificada or EstadoTarea.Anulada)
        {
            throw new ErrorDeConflicto("La tarea ya no se puede editar en su estado actual.");
        }

        if (tarea.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La tarea fue modificada por otro usuario. Recargá los datos.");
        }

        var tipoTarea = await ObtenerTipoTareaValidoAsync(
            dto.TipoTareaId, tarea.EmpresaId, cancellationToken);

        tarea.TipoTareaId = tipoTarea.Id;
        tarea.Descripcion = Limpiar(dto.Descripcion);
        tarea.FechaPlanificada = Normalizar(dto.FechaPlanificada);

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(tarea);
    }

    /// <summary>
    /// Asigna la tarea a un usuario o a un contratista (exactamente uno) y la
    /// pasa al estado Asignada.
    /// </summary>
    public async Task<TareaDto> AsignarAsync(
        Guid id,
        AsignarTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        if (!Permisos.PuedeAsignarTarea(_usuario.Rol))
        {
            throw new ErrorDePermiso("El rol del usuario no permite asignar tareas.");
        }

        var tarea = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        if (tarea is null)
        {
            throw new ErrorNoEncontrado("La tarea no existe.");
        }

        if (tarea.Estado is not (EstadoTarea.Planificada or EstadoTarea.Asignada))
        {
            throw new ErrorDeConflicto("Solo se pueden asignar tareas planificadas o ya asignadas.");
        }

        if (tarea.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La tarea fue modificada por otro usuario. Recargá los datos.");
        }

        // Debe venir exactamente un ejecutor (usuario XOR contratista).
        if ((dto.AsignadaAUsuarioId is null) == (dto.AsignadaAContratistaId is null))
        {
            throw new ErrorDeValidacion("Indicá exactamente un ejecutor: usuario o contratista.");
        }

        if (dto.AsignadaAUsuarioId is { } usuarioId)
        {
            var usuario = await _usuarios.ObtenerPorIdAsync(usuarioId, conDetalle: false, cancellationToken);

            if (usuario is null
                || !usuario.Activo
                || usuario.EmpresaId != tarea.EmpresaId
                || usuario.Rol is not (RolUsuario.OperarioCampo or RolUsuario.Contratista))
            {
                throw new ErrorDeValidacion(
                    "El ejecutor debe ser un usuario activo de la misma empresa con rol Operario o Contratista.");
            }

            tarea.AsignadaAUsuarioId = usuario.Id;
            tarea.AsignadaAContratistaId = null;
        }
        else if (dto.AsignadaAContratistaId is { } contratistaId)
        {
            var contratista = await _contratistas.ObtenerPorIdAsync(contratistaId, cancellationToken);

            if (contratista is null
                || !contratista.Activo
                || contratista.EmpresaId != tarea.EmpresaId)
            {
                throw new ErrorDeValidacion(
                    "El contratista debe existir, estar activo y pertenecer a la misma empresa.");
            }

            tarea.AsignadaAContratistaId = contratista.Id;
            tarea.AsignadaAUsuarioId = null;
        }

        if (dto.FechaPlanificada is { } fechaPlanificada)
        {
            tarea.FechaPlanificada = Normalizar(fechaPlanificada);
        }

        tarea.Estado = EstadoTarea.Asignada;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        _unidadDeTrabajo.DescartarCambios();
        var asignada = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        return Mapeos.ADto(asignada!);
    }

    /// <summary>
    /// Registra la realización de la tarea: guarda insumos y maquinaria usados,
    /// calcula el costo y pasa al estado Realizada. Solo el ejecutor asignado.
    /// </summary>
    public async Task<TareaDto> RealizarAsync(
        Guid id,
        RealizarTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        if (!Permisos.PuedeEjecutarTarea(_usuario.Rol))
        {
            throw new ErrorDePermiso("El rol del usuario no permite ejecutar tareas.");
        }

        var tarea = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        if (tarea is null)
        {
            throw new ErrorNoEncontrado("La tarea no existe.");
        }

        if (tarea.Estado != EstadoTarea.Asignada)
        {
            throw new ErrorDeConflicto("Solo se pueden realizar tareas asignadas.");
        }

        if (tarea.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La tarea fue modificada por otro usuario. Recargá los datos.");
        }

        if (!await EsEjecutorAsync(tarea, cancellationToken))
        {
            throw new ErrorDePermiso("La tarea está asignada a otro ejecutor.");
        }

        var fecha = Normalizar(dto.FechaRealizacion ?? DateTime.UtcNow);
        if (fecha > DateTime.UtcNow)
        {
            throw new ErrorDeValidacion("La fecha de realización no puede ser futura.");
        }

        if (tarea.FechaPlanificada is { } planificada && fecha < planificada.Date)
        {
            throw new ErrorDeValidacion("La fecha de realización no puede ser anterior a la planificada.");
        }

        var recursos = dto.Recursos ?? [];
        var insumosSolicitados = recursos
            .Where(r => r.Tipo == TipoRecursoTarea.Insumo)
            .ToList();
        var maquinariasSolicitadas = recursos
            .Where(r => r.Tipo == TipoRecursoTarea.Maquinaria)
            .ToList();

        // No se permite repetir el mismo recurso en la tarea.
        if (insumosSolicitados.Select(r => r.RecursoId).Distinct().Count() != insumosSolicitados.Count)
        {
            throw new ErrorDeValidacion("Un insumo está repetido en los recursos de la tarea.");
        }

        if (maquinariasSolicitadas.Select(r => r.RecursoId).Distinct().Count() != maquinariasSolicitadas.Count)
        {
            throw new ErrorDeValidacion("Una maquinaria está repetida en los recursos de la tarea.");
        }

        // Insumos: se congela el precio unitario actual y se calcula el costo.
        decimal costoInsumos = 0;
        foreach (var recurso in insumosSolicitados)
        {
            var insumo = await _insumos.ObtenerPorIdAsync(recurso.RecursoId, cancellationToken);

            if (insumo is null || insumo.EmpresaId != tarea.EmpresaId)
            {
                throw new ErrorNoEncontrado("Uno de los insumos no existe en la empresa.");
            }

            if (!insumo.Activo)
            {
                throw new ErrorDeConflicto($"El insumo '{insumo.Nombre}' está inactivo.");
            }

            var cantidad = decimal.Round(recurso.Cantidad, 4);
            var costoTotal = decimal.Round(cantidad * (insumo.PrecioUnitario ?? 0), 2);
            costoInsumos += costoTotal;

            _tareas.AgregarInsumo(new TareaInsumo
            {
                EmpresaId = tarea.EmpresaId,
                TareaId = tarea.Id,
                InsumoId = insumo.Id,
                Cantidad = cantidad,
                PrecioUnitario = insumo.PrecioUnitario,
                CostoTotal = costoTotal
            });
        }

        // Maquinaria: se congela el costo por hora actual y se calcula el costo.
        decimal costoMaquinaria = 0;
        foreach (var recurso in maquinariasSolicitadas)
        {
            var maquinaria = await _maquinarias.ObtenerPorIdAsync(recurso.RecursoId, cancellationToken);

            if (maquinaria is null || maquinaria.EmpresaId != tarea.EmpresaId)
            {
                throw new ErrorNoEncontrado("Una de las maquinarias no existe en la empresa.");
            }

            if (!maquinaria.Activo)
            {
                throw new ErrorDeConflicto($"La maquinaria '{maquinaria.Nombre}' está inactiva.");
            }

            var horas = decimal.Round(recurso.Cantidad, 2);
            var costoTotal = decimal.Round(horas * (maquinaria.CostoHora ?? 0), 2);
            costoMaquinaria += costoTotal;

            _tareas.AgregarMaquinaria(new TareaMaquinaria
            {
                EmpresaId = tarea.EmpresaId,
                TareaId = tarea.Id,
                MaquinariaId = maquinaria.Id,
                Horas = horas,
                CostoHora = maquinaria.CostoHora,
                CostoTotal = costoTotal
            });
        }

        tarea.Resultado = dto.Resultado.Trim();
        tarea.FechaRealizacion = fecha;
        tarea.SolucionoProblema = dto.SolucionoProblema;
        tarea.Costo = costoInsumos + costoMaquinaria;
        tarea.Estado = EstadoTarea.Realizada;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        _unidadDeTrabajo.DescartarCambios();
        var realizada = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        return Mapeos.ADto(realizada!);
    }

    /// <summary>Verifica una tarea realizada y la pasa a Verificada.</summary>
    public async Task<TareaDto> VerificarAsync(
        Guid id,
        VerificarTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        if (!Permisos.PuedeVerificarTarea(_usuario.Rol))
        {
            throw new ErrorDePermiso("El rol del usuario no permite verificar tareas.");
        }

        var tarea = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        if (tarea is null)
        {
            throw new ErrorNoEncontrado("La tarea no existe.");
        }

        if (tarea.Estado != EstadoTarea.Realizada)
        {
            throw new ErrorDeConflicto("Solo se pueden verificar tareas realizadas.");
        }

        if (tarea.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La tarea fue modificada por otro usuario. Recargá los datos.");
        }

        var fecha = Normalizar(dto.FechaComprobacion ?? DateTime.UtcNow);
        if (fecha > DateTime.UtcNow)
        {
            throw new ErrorDeValidacion("La fecha de comprobación no puede ser futura.");
        }

        if (tarea.FechaRealizacion is { } realizada && fecha < realizada)
        {
            throw new ErrorDeValidacion(
                "La fecha de comprobación no puede ser anterior a la realización.");
        }

        tarea.FechaComprobacion = fecha;
        tarea.SolucionoProblema = dto.SolucionoProblema;
        tarea.VerificadaPorUsuarioId = _usuario.UsuarioId
            ?? throw new ErrorDeAutenticacion("No se pudo identificar al usuario.");
        tarea.Estado = EstadoTarea.Verificada;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        _unidadDeTrabajo.DescartarCambios();
        var verificada = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        return Mapeos.ADto(verificada!);
    }

    /// <summary>Anula una tarea que todavía no fue verificada.</summary>
    public async Task<TareaDto> AnularAsync(
        Guid id,
        AnularTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        if (!Permisos.PuedeVerificarTarea(_usuario.Rol))
        {
            throw new ErrorDePermiso("El rol del usuario no permite anular tareas.");
        }

        var tarea = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        if (tarea is null)
        {
            throw new ErrorNoEncontrado("La tarea no existe.");
        }

        if (tarea.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La tarea fue modificada por otro usuario. Recargá los datos.");
        }

        if (tarea.Estado == EstadoTarea.Anulada)
        {
            return Mapeos.ADto(tarea);
        }

        if (tarea.Estado == EstadoTarea.Verificada)
        {
            throw new ErrorDeConflicto("Una tarea verificada no se puede anular.");
        }

        tarea.Estado = EstadoTarea.Anulada;
        tarea.MotivoAnulacion = dto.MotivoAnulacion.Trim();

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(tarea);
    }

    /// <summary>
    /// Baja lógica de una tarea. Es equivalente a anular, pero recibe el motivo
    /// como parámetro simple (usado por sincronización).
    /// </summary>
    public async Task DesactivarAsync(
        Guid id,
        string? motivo,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Tareas);

        if (!Permisos.PuedeVerificarTarea(_usuario.Rol))
        {
            throw new ErrorDePermiso("El rol del usuario no permite anular tareas.");
        }

        var tarea = await _tareas.ObtenerPorIdAsync(id, cancellationToken);
        if (tarea is null)
        {
            throw new ErrorNoEncontrado("La tarea no existe.");
        }

        if (tarea.Estado == EstadoTarea.Anulada)
        {
            return;
        }

        if (tarea.Estado == EstadoTarea.Verificada)
        {
            throw new ErrorDeConflicto("Una tarea verificada no se puede anular.");
        }

        tarea.Estado = EstadoTarea.Anulada;
        tarea.MotivoAnulacion = string.IsNullOrWhiteSpace(motivo)
            ? "Anulada por el usuario."
            : motivo.Trim();

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>Valida que el potrero de campaña exista, sea de la empresa y no esté anulado.</summary>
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

    /// <summary>Valida que el tipo de tarea exista, sea de la empresa y esté activo.</summary>
    private async Task<TipoTarea> ObtenerTipoTareaValidoAsync(
        Guid id,
        Guid empresaId,
        CancellationToken cancellationToken)
    {
        var tipoTarea = await _tiposTarea.ObtenerPorIdAsync(id, cancellationToken);

        if (tipoTarea is null || tipoTarea.EmpresaId != empresaId)
        {
            throw new ErrorNoEncontrado("El tipo de tarea no existe en la empresa.");
        }

        if (!tipoTarea.Activo)
        {
            throw new ErrorDeConflicto("El tipo de tarea está inactivo.");
        }

        return tipoTarea;
    }

    /// <summary>Devuelve el contratista vinculado al usuario autenticado, si lo hay.</summary>
    private async Task<Contratista?> ObtenerContratistaActualAsync(
        CancellationToken cancellationToken)
    {
        if (_usuario.UsuarioId is not { } usuarioId)
        {
            return null;
        }

        return await _contratistas.ObtenerPorUsuarioAsync(usuarioId, cancellationToken);
    }

    /// <summary>Si el usuario es contratista, exige que la tarea sea suya.</summary>
    private async Task ExigirAlcanceContratistaAsync(
        Tarea tarea,
        CancellationToken cancellationToken)
    {
        if (_usuario.Rol is not RolUsuario.Contratista)
        {
            return;
        }

        var contratista = await ObtenerContratistaActualAsync(cancellationToken);

        if (contratista is null || tarea.AsignadaAContratistaId != contratista.Id)
        {
            throw new ErrorDePermiso("La tarea no está asignada al contratista autenticado.");
        }
    }

    /// <summary>Indica si el usuario autenticado es el ejecutor asignado de la tarea.</summary>
    private async Task<bool> EsEjecutorAsync(
        Tarea tarea,
        CancellationToken cancellationToken)
    {
        if (tarea.AsignadaAUsuarioId is { } usuarioAsignado
            && usuarioAsignado == _usuario.UsuarioId)
        {
            return true;
        }

        if (tarea.AsignadaAContratistaId is { } contratistaAsignado)
        {
            var contratista = await ObtenerContratistaActualAsync(cancellationToken);
            return contratista is not null && contratista.Id == contratistaAsignado;
        }

        return false;
    }

    /// <summary>Convierte cualquier fecha a UTC.</summary>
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
