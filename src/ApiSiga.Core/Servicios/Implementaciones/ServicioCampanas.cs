using ApiSiga.Contracts;
using ApiSiga.Contracts.Campanas;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de campañas. Reglas importantes:
/// un potrero no puede estar en dos campañas con fechas solapadas, las bajas
/// son lógicas y cada potrero de la campaña tiene su propio ciclo de vida.
/// </summary>
public sealed class ServicioCampanas : IServicioCampanas
{
    private readonly IRepositorioCampanas _campanas;
    private readonly IRepositorioCultivos _cultivos;
    private readonly IRepositorioPotreros _potreros;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioCampanas(
        IRepositorioCampanas campanas,
        IRepositorioCultivos cultivos,
        IRepositorioPotreros potreros,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _campanas = campanas;
        _cultivos = cultivos;
        _potreros = potreros;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista las campañas visibles para el usuario.</summary>
    public async Task<IReadOnlyList<CampanaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirAnuladas = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Campanas);

        var filtroEmpresa = _usuario.ResolverEmpresaFiltro(empresaId);
        var campanas = await _campanas.ListarAsync(
            filtroEmpresa, incluirAnuladas, cancellationToken);

        return campanas.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene una campaña o lanza 404.</summary>
    public async Task<CampanaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Campanas);

        var campana = await _campanas.ObtenerPorIdAsync(id, cancellationToken);

        return campana is null
            ? throw new ErrorNoEncontrado("La campaña no existe.")
            : Mapeos.ADto(campana);
    }

    /// <summary>
    /// Crea una campaña con sus potreros. Valida fechas, cultivo, potreros,
    /// solapamientos y nombre único.
    /// </summary>
    public async Task<CampanaDto> CrearAsync(
        CrearCampanaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Campanas);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);

        if (dto.FechaFin is { } fin && fin < dto.FechaInicio)
        {
            throw new ErrorDeValidacion("La fecha de fin no puede ser anterior a la de inicio.");
        }

        if (dto.PotreroIds.Count == 0)
        {
            throw new ErrorDeValidacion("Seleccioná al menos un potrero.");
        }

        var cultivo = await _cultivos.ObtenerPorIdAsync(dto.CultivoId, cancellationToken);

        if (cultivo is null || cultivo.EmpresaId != empresaId)
        {
            throw new ErrorNoEncontrado("El cultivo no existe en la empresa.");
        }

        if (!cultivo.Activo)
        {
            throw new ErrorDeConflicto("El cultivo está inactivo y no se puede usar en una campaña nueva.");
        }

        var idsPotreros = dto.PotreroIds.Distinct().ToList();
        var potreros = await _potreros.ObtenerPorIdsAsync(idsPotreros, cancellationToken);

        if (potreros.Count != idsPotreros.Count)
        {
            throw new ErrorNoEncontrado("Uno o más potreros no existen.");
        }

        if (potreros.Any(p => p.EmpresaId != empresaId))
        {
            throw new ErrorDePermiso("Hay potreros de otra empresa.");
        }

        if (potreros.Any(p => !p.Activo))
        {
            throw new ErrorDeConflicto("Hay potreros inactivos seleccionados.");
        }

        // Regla clave: ningún potrero puede estar en otra campaña activa en ese período.
        var solapados = await _campanas.BuscarPotrerosSolapadosAsync(
            idsPotreros, dto.FechaInicio, dto.FechaFin, null, cancellationToken);

        if (solapados.Count > 0)
        {
            throw new ErrorDeConflicto(
                "Los potreros seleccionados ya tienen una campaña activa en ese período.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _campanas.ExisteNombreAsync(empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe una campaña con ese nombre en la empresa.");
        }

        var campana = new Campana
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            CultivoId = cultivo.Id,
            FechaInicio = dto.FechaInicio,
            FechaFin = dto.FechaFin,
            Estado = EstadoCampana.Planificada
        };

        // Se crea una asignación por cada potrero, en estado Planificada.
        foreach (var potrero in potreros)
        {
            campana.CampanaPotreros.Add(new CampanaPotrero
            {
                EmpresaId = empresaId,
                CampanaId = campana.Id,
                PotreroId = potrero.Id,
                FechaInicio = dto.FechaInicio,
                FechaFin = dto.FechaFin,
                Estado = EstadoCampana.Planificada
            });
        }

        _campanas.Agregar(campana);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        // Se recarga para devolver la campaña con sus potreros completos.
        _unidadDeTrabajo.DescartarCambios();
        var creada = await _campanas.ObtenerPorIdAsync(campana.Id, cancellationToken);

        return Mapeos.ADto(creada!);
    }

    /// <summary>
    /// Actualiza una campaña. Si se envía la lista de potreros, reemplaza la
    /// selección anterior (altas y bajas lógicas).
    /// </summary>
    public async Task<CampanaDto> ActualizarAsync(
        Guid id,
        ActualizarCampanaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Campanas);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        if (dto.FechaFin is { } fin && fin < dto.FechaInicio)
        {
            throw new ErrorDeValidacion("La fecha de fin no puede ser anterior a la de inicio.");
        }

        var campana = await _campanas.ObtenerPorIdAsync(id, cancellationToken);

        if (campana is null)
        {
            throw new ErrorNoEncontrado("La campaña no existe.");
        }

        if (campana.Version != dto.Version)
        {
            throw new ErrorDeConflicto(
                "La campaña fue modificada por otro usuario. Recargá los datos.");
        }

        var cultivo = await _cultivos.ObtenerPorIdAsync(dto.CultivoId, cancellationToken);

        if (cultivo is null || cultivo.EmpresaId != campana.EmpresaId)
        {
            throw new ErrorNoEncontrado("El cultivo no existe en la empresa.");
        }

        // Un cultivo inactivo se permite conservar, pero no asignar de nuevo.
        if (!cultivo.Activo && cultivo.Id != campana.CultivoId)
        {
            throw new ErrorDeConflicto("El cultivo está inactivo y no se puede asignar.");
        }

        var idsSolicitados = dto.PotreroIds?.Distinct().ToList();
        List<Potrero>? potrerosSolicitados = null;

        if (idsSolicitados is not null)
        {
            if (idsSolicitados.Count == 0)
            {
                throw new ErrorDeValidacion("Seleccioná al menos un potrero.");
            }

            potrerosSolicitados = (await _potreros.ObtenerPorIdsAsync(
                idsSolicitados, cancellationToken)).ToList();

            if (potrerosSolicitados.Count != idsSolicitados.Count)
            {
                throw new ErrorNoEncontrado("Uno o más potreros no existen.");
            }

            if (potrerosSolicitados.Any(p => p.EmpresaId != campana.EmpresaId))
            {
                throw new ErrorDePermiso("Hay potreros de otra empresa.");
            }

            if (potrerosSolicitados.Any(p => !p.Activo))
            {
                throw new ErrorDeConflicto("Hay potreros inactivos seleccionados.");
            }
        }

        var nombre = dto.Nombre.Trim();
        if (await _campanas.ExisteNombreAsync(
                campana.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otra campaña con ese nombre en la empresa.");
        }

        // Si no se envía lista, se validan los potreros actuales no anulados.
        var potrerosParaValidar = idsSolicitados
            ?? campana.CampanaPotreros
                .Where(cp => cp.Estado != EstadoCampana.Anulada)
                .Select(cp => cp.PotreroId)
                .Distinct()
                .ToList();

        // Se revalida el solapamiento salvo que la campaña se esté anulando.
        if (dto.Estado != EstadoCampana.Anulada && potrerosParaValidar.Count > 0)
        {
            var solapados = await _campanas.BuscarPotrerosSolapadosAsync(
                potrerosParaValidar, dto.FechaInicio, dto.FechaFin, id, cancellationToken);

            if (solapados.Count > 0)
            {
                throw new ErrorDeConflicto(
                    "Los potreros de la campaña ya tienen otra campaña activa en ese período.");
            }
        }

        campana.Nombre = nombre;
        campana.CultivoId = cultivo.Id;
        campana.FechaInicio = dto.FechaInicio;
        campana.FechaFin = dto.FechaFin;
        campana.Estado = dto.Estado;

        if (idsSolicitados is not null)
        {
            SincronizarPotreros(campana, idsSolicitados, potrerosSolicitados!, dto);
        }

        // Si la campaña se anula, se anulan también todas sus asignaciones.
        if (dto.Estado == EstadoCampana.Anulada)
        {
            foreach (var asignacion in campana.CampanaPotreros)
            {
                asignacion.Estado = EstadoCampana.Anulada;
            }
        }

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        _unidadDeTrabajo.DescartarCambios();
        var actualizada = await _campanas.ObtenerPorIdAsync(id, cancellationToken);

        return Mapeos.ADto(actualizada!);
    }

    /// <summary>Cierra un potrero concreto dentro de una campaña.</summary>
    public async Task<CampanaPotreroDto> CerrarPotreroAsync(
        Guid id,
        Guid campanaPotreroId,
        CerrarCampanaPotreroDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Campanas);

        var campana = await _campanas.ObtenerPorIdAsync(id, cancellationToken);

        if (campana is null)
        {
            throw new ErrorNoEncontrado("La campaña no existe.");
        }

        if (campana.Estado == EstadoCampana.Anulada)
        {
            throw new ErrorDeConflicto("La campaña está anulada y no se pueden cerrar sus potreros.");
        }

        var asignacion = campana.CampanaPotreros
            .FirstOrDefault(cp => cp.Id == campanaPotreroId);

        if (asignacion is null)
        {
            throw new ErrorNoEncontrado("El potrero de la campaña no existe.");
        }

        if (dto.Version is { } version && asignacion.Version != version)
        {
            throw new ErrorDeConflicto(
                "El potrero de la campaña fue modificado por otro usuario. Recargá los datos.");
        }

        if (asignacion.Estado == EstadoCampana.Anulada)
        {
            throw new ErrorDeConflicto("El potrero de la campaña está anulado.");
        }

        // Si ya estaba cerrado, se devuelve tal cual (operación idempotente).
        if (asignacion.Estado == EstadoCampana.Cerrada)
        {
            return Mapeos.ADto(asignacion);
        }

        var fechaFin = dto.FechaFin ?? DateTime.UtcNow;

        if (fechaFin < asignacion.FechaInicio)
        {
            throw new ErrorDeValidacion(
                "La fecha de fin no puede ser anterior a la de inicio del potrero.");
        }

        asignacion.FechaFin = fechaFin;
        asignacion.Estado = EstadoCampana.Cerrada;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(asignacion);
    }

    /// <summary>
    /// Sincroniza las asignaciones de potrero con la lista solicitada:
    /// las que sobran se anulan (baja lógica) y las nuevas se agregan.
    /// </summary>
    private void SincronizarPotreros(
        Campana campana,
        IReadOnlyCollection<Guid> idsSolicitados,
        IReadOnlyCollection<Potrero> potrerosSolicitados,
        ActualizarCampanaDto dto)
    {
        var solicitados = idsSolicitados.ToHashSet();
        var existentes = campana.CampanaPotreros.ToDictionary(cp => cp.PotreroId);

        foreach (var asignacion in campana.CampanaPotreros)
        {
            if (!solicitados.Contains(asignacion.PotreroId))
            {
                // Baja lógica: no se borra para no perder eventos, tareas ni auditoría.
                asignacion.Estado = EstadoCampana.Anulada;
                continue;
            }

            // Un potrero ya cerrado conserva su ciclo y su fecha de cierre.
            if (asignacion.Estado == EstadoCampana.Cerrada)
            {
                continue;
            }

            asignacion.Estado = dto.Estado;
            asignacion.FechaInicio = dto.FechaInicio;
            asignacion.FechaFin = dto.FechaFin;
        }

        foreach (var potrero in potrerosSolicitados)
        {
            if (existentes.ContainsKey(potrero.Id))
            {
                continue;
            }

            _campanas.AgregarPotrero(new CampanaPotrero
            {
                EmpresaId = campana.EmpresaId,
                CampanaId = campana.Id,
                PotreroId = potrero.Id,
                FechaInicio = dto.FechaInicio,
                FechaFin = dto.FechaFin,
                Estado = dto.Estado
            });
        }
    }

    /// <summary>Anula la campaña y todas sus asignaciones (baja lógica).</summary>
    public async Task AnularAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Campanas);

        var campana = await _campanas.ObtenerPorIdAsync(id, cancellationToken);

        if (campana is null)
        {
            throw new ErrorNoEncontrado("La campaña no existe.");
        }

        if (campana.Estado == EstadoCampana.Anulada)
        {
            return;
        }

        campana.Estado = EstadoCampana.Anulada;
        foreach (var asignacion in campana.CampanaPotreros)
        {
            asignacion.Estado = EstadoCampana.Anulada;
        }

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}
