using ApiSiga.Contracts;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Repositorios;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia.Repositorios;

/// <summary>
/// Acceso a tareas. Carga los datos relacionados (potrero, tipo, ejecutores y
/// recursos) para devolver la tarea completa.
/// </summary>
public sealed class RepositorioTareas : IRepositorioTareas
{
    private readonly SigaDbContext _db;

    public RepositorioTareas(SigaDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Tarea>> ListarAsync(
        Guid? empresaId,
        Guid? campanaId,
        Guid? potreroId,
        EstadoTarea? estado,
        Guid? ejecutorUsuarioId,
        Guid? ejecutorContratistaId,
        DateTime? desde,
        DateTime? hasta,
        bool incluirAnuladas,
        CancellationToken cancellationToken = default)
    {
        var consulta = _db.Tareas
            .AsNoTracking()
            .Include(t => t.CampanaPotrero)
                .ThenInclude(cp => cp.Potrero)
            .Include(t => t.TipoTarea)
            .Include(t => t.CreadaPor)
            .Include(t => t.AsignadaAUsuario)
            .Include(t => t.AsignadaAContratista)
            .Include(t => t.VerificadaPor)
            .Include(t => t.TareaInsumos)
                .ThenInclude(ti => ti.Insumo)
            .Include(t => t.TareaMaquinarias)
                .ThenInclude(tm => tm.Maquinaria)
            .AsQueryable();

        if (empresaId is { } idEmpresa)
        {
            consulta = consulta.Where(t => t.EmpresaId == idEmpresa);
        }

        if (campanaId is { } idCampana)
        {
            consulta = consulta.Where(t => t.CampanaPotrero.CampanaId == idCampana);
        }

        if (potreroId is { } idPotrero)
        {
            consulta = consulta.Where(t => t.CampanaPotrero.PotreroId == idPotrero);
        }

        if (estado is { } estadoFiltro)
        {
            consulta = consulta.Where(t => t.Estado == estadoFiltro);
        }

        if (ejecutorUsuarioId is { } idUsuario)
        {
            consulta = consulta.Where(t => t.AsignadaAUsuarioId == idUsuario);
        }

        if (ejecutorContratistaId is { } idContratista)
        {
            consulta = consulta.Where(t => t.AsignadaAContratistaId == idContratista);
        }

        if (desde is { } fechaDesde)
        {
            consulta = consulta.Where(t => t.FechaPlanificada != null && t.FechaPlanificada >= fechaDesde);
        }

        if (hasta is { } fechaHasta)
        {
            consulta = consulta.Where(t => t.FechaPlanificada != null && t.FechaPlanificada <= fechaHasta);
        }

        if (!incluirAnuladas)
        {
            consulta = consulta.Where(t => t.Estado != EstadoTarea.Anulada);
        }

        return await consulta
            .OrderByDescending(t => t.FechaPlanificada ?? t.FechaCreacion)
            .ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Tarea?> ObtenerPorIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _db.Tareas
            .Include(t => t.CampanaPotrero)
                .ThenInclude(cp => cp.Potrero)
            .Include(t => t.TipoTarea)
            .Include(t => t.CreadaPor)
            .Include(t => t.AsignadaAUsuario)
            .Include(t => t.AsignadaAContratista)
            .Include(t => t.VerificadaPor)
            .Include(t => t.TareaInsumos)
                .ThenInclude(ti => ti.Insumo)
            .Include(t => t.TareaMaquinarias)
                .ThenInclude(tm => tm.Maquinaria)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public void Agregar(Tarea tarea) => _db.Tareas.Add(tarea);

    public void AgregarInsumo(TareaInsumo insumo) => _db.TareaInsumos.Add(insumo);

    public void AgregarMaquinaria(TareaMaquinaria maquinaria) => _db.TareaMaquinarias.Add(maquinaria);
}
