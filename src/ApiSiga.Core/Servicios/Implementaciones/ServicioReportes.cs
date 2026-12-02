using ApiSiga.Contracts;
using ApiSiga.Contracts.Reportes;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Construye los reportes de solo lectura agrupando eventos y tareas.
/// Los datos se leen con repositorios y se resumen en memoria.
/// </summary>
public sealed class ServicioReportes : IServicioReportes
{
    private readonly IRepositorioEventos _eventos;
    private readonly IRepositorioTareas _tareas;
    private readonly IRepositorioCampanas _campanas;
    private readonly IUsuarioActual _usuario;

    public ServicioReportes(
        IRepositorioEventos eventos,
        IRepositorioTareas tareas,
        IRepositorioCampanas campanas,
        IUsuarioActual usuario)
    {
        _eventos = eventos;
        _tareas = tareas;
        _campanas = campanas;
        _usuario = usuario;
    }

    /// <summary>
    /// Resumen de actividad: cuenta eventos y tareas por estado y por tipo en
    /// un rango de fechas.
    /// </summary>
    public async Task<ActividadReporteDto> ActividadAsync(
        Guid? empresaId = null,
        DateTime? desde = null,
        DateTime? hasta = null,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Reportes);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);

        // Se traen eventos y tareas con sus tipos para poder agrupar.
        var eventos = await _eventos.ListarAsync(
            filtro, null, null, null, desde, hasta, true, null, cancellationToken);
        var tareas = await _tareas.ListarAsync(
            filtro, null, null, null, null, null, desde, hasta, true, cancellationToken);

        var eventosPorTipo = eventos
            .Where(e => e.Estado != EstadoEvento.Anulado)
            .GroupBy(e => e.TipoEvento?.Nombre ?? "Sin tipo")
            .Select(g => new ConteoDto(g.Key, g.Count()))
            .OrderByDescending(c => c.Cantidad)
            .ThenBy(c => c.Clave)
            .ToList();

        var tareasPorTipo = tareas
            .Where(t => t.Estado != EstadoTarea.Anulada)
            .GroupBy(t => t.TipoTarea?.Nombre ?? "Sin tipo")
            .Select(g => new ConteoDto(g.Key, g.Count()))
            .OrderByDescending(c => c.Cantidad)
            .ThenBy(c => c.Clave)
            .ToList();

        return new ActividadReporteDto(
            desde,
            hasta,
            eventos.Count(e => e.Estado != EstadoEvento.Anulado),
            eventos.Count(e => e.Estado == EstadoEvento.Anulado),
            tareas.Count(t => t.Estado != EstadoTarea.Anulada),
            tareas.Count(t => t.Estado == EstadoTarea.Realizada),
            tareas.Count(t => t.Estado == EstadoTarea.Verificada),
            tareas.Count(t => t.Estado == EstadoTarea.Anulada),
            eventosPorTipo,
            tareasPorTipo);
    }

    /// <summary>
    /// Reporte de costos: suma insumos y maquinaria (opcionalmente de una campaña)
    /// y los desglosa por tipo de tarea.
    /// </summary>
    public async Task<CostosReporteDto> CostosAsync(
        Guid? empresaId = null,
        Guid? campanaId = null,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Reportes);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);

        string? nombreCampana = null;

        // Si se filtra por campaña, se valida que exista y sea de la empresa.
        if (campanaId is { } idCampana)
        {
            var campana = await _campanas.ObtenerPorIdAsync(idCampana, cancellationToken);

            if (campana is null || (filtro is { } idEmpresa && campana.EmpresaId != idEmpresa))
            {
                throw new ErrorNoEncontrado("La campaña no existe en la empresa.");
            }

            nombreCampana = campana.Nombre;
        }

        var tareas = await _tareas.ListarAsync(
            filtro, campanaId, null, null, null, null, null, null, false, cancellationToken);

        // Costos totales sumando los recursos de cada tarea.
        var costoInsumos = tareas.Sum(t =>
            t.TareaInsumos.Sum(i => i.CostoTotal ?? 0));
        var costoMaquinaria = tareas.Sum(t =>
            t.TareaMaquinarias.Sum(m => m.CostoTotal ?? 0));

        var porTipoTarea = tareas
            .GroupBy(t => t.TipoTarea?.Nombre ?? "Sin tipo")
            .Select(g => new CostoPorTipoTareaDto(
                g.Key,
                g.Sum(t => t.TareaInsumos.Sum(i => i.CostoTotal ?? 0)),
                g.Sum(t => t.TareaMaquinarias.Sum(m => m.CostoTotal ?? 0)),
                g.Sum(t => t.TareaInsumos.Sum(i => i.CostoTotal ?? 0)
                         + t.TareaMaquinarias.Sum(m => m.CostoTotal ?? 0))))
            .OrderByDescending(c => c.CostoTotal)
            .ThenBy(c => c.TipoTarea)
            .ToList();

        return new CostosReporteDto(
            campanaId,
            nombreCampana,
            costoInsumos,
            costoMaquinaria,
            tareas.Sum(t => t.Costo ?? 0),
            costoInsumos + costoMaquinaria,
            porTipoTarea);
    }

    /// <summary>Conteo de tareas agrupadas por estado, tipo y potrero.</summary>
    public async Task<TareasReporteDto> TareasAsync(
        Guid? empresaId = null,
        EstadoTarea? estado = null,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Reportes);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);

        var tareas = await _tareas.ListarAsync(
            filtro, null, null, estado, null, null, null, null, false, cancellationToken);

        var porEstado = tareas
            .GroupBy(t => t.Estado.ToString())
            .Select(g => new ConteoDto(g.Key, g.Count()))
            .OrderByDescending(c => c.Cantidad)
            .ThenBy(c => c.Clave)
            .ToList();

        var porTipo = tareas
            .GroupBy(t => t.TipoTarea?.Nombre ?? "Sin tipo")
            .Select(g => new ConteoDto(g.Key, g.Count()))
            .OrderByDescending(c => c.Cantidad)
            .ThenBy(c => c.Clave)
            .ToList();

        var porPotrero = tareas
            .GroupBy(t => t.CampanaPotrero?.Potrero?.Nombre ?? "Sin potrero")
            .Select(g => new ConteoDto(g.Key, g.Count()))
            .OrderByDescending(c => c.Cantidad)
            .ThenBy(c => c.Clave)
            .ToList();

        return new TareasReporteDto(tareas.Count, porEstado, porTipo, porPotrero);
    }
}
