using ApiSiga.Contracts;
using ApiSiga.Contracts.Campanas;
using ApiSiga.Contracts.Catalogos;
using ApiSiga.Contracts.Contratistas;
using ApiSiga.Contracts.Cultivos;
using ApiSiga.Contracts.Empresas;
using ApiSiga.Contracts.Establecimientos;
using ApiSiga.Contracts.Eventos;
using ApiSiga.Contracts.Insumos;
using ApiSiga.Contracts.Maquinaria;
using ApiSiga.Contracts.Potreros;
using ApiSiga.Contracts.Tareas;
using ApiSiga.Contracts.Usuarios;
using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Conversiones;

/// <summary>
/// Traducción de entidades de dominio a DTOs de Contracts.
/// Vive en Core porque los servicios devuelven DTOs listos para la API.
/// Cada método <c>ADto</c> convierte una entidad en el objeto que viaja al cliente.
/// </summary>
public static class Mapeos
{
    /// <summary>Convierte una empresa en su DTO.</summary>
    public static EmpresaDto ADto(Empresa e) =>
        new(e.Id, e.Nombre, e.RazonSocial, e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte un establecimiento e incluye el nombre de su empresa.</summary>
    public static EstablecimientoDto ADto(Establecimiento e) =>
        new(e.Id, e.EmpresaId, e.Empresa?.Nombre ?? string.Empty, e.Nombre, e.Ubicacion,
            e.Responsables, e.SuperficieHa, e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte un potrero e incluye el nombre de su establecimiento.</summary>
    public static PotreroDto ADto(Potrero e) =>
        new(e.Id, e.EmpresaId, e.EstablecimientoId, e.Establecimiento?.Nombre ?? string.Empty,
            e.Nombre, e.SuperficieHa, e.Limites, e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte un cultivo en su DTO.</summary>
    public static CultivoDto ADto(Cultivo e) =>
        new(e.Id, e.EmpresaId, e.Nombre, e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte la asignación de un potrero a una campaña.</summary>
    public static CampanaPotreroDto ADto(CampanaPotrero e) =>
        new(e.Id, e.PotreroId, e.Potrero?.Nombre ?? string.Empty, e.FechaInicio, e.FechaFin,
            e.Estado, e.Version);

    /// <summary>
    /// Convierte una campaña. Solo incluye los potreros no anulados, ordenados
    /// por nombre, para que el cliente no vea asignaciones dadas de baja.
    /// </summary>
    public static CampanaDto ADto(Campana e) =>
        new(e.Id, e.EmpresaId, e.Nombre, e.CultivoId, e.Cultivo?.Nombre ?? string.Empty,
            e.FechaInicio, e.FechaFin, e.Estado, e.FechaCreacion, e.Version,
            e.CampanaPotreros
                .Where(cp => cp.Estado != EstadoCampana.Anulada)
                .OrderBy(cp => cp.Potrero?.Nombre)
                .Select(ADto)
                .ToList());

    /// <summary>
    /// Convierte un usuario e incluye solo los establecimientos asignados
    /// (sin duplicados y ordenados por nombre).
    /// </summary>
    public static UsuarioDto ADto(Usuario e) =>
        new(e.Id, e.Nombre, e.Email, e.Rol, e.Activo, e.EmpresaId, e.Empresa?.Nombre,
            e.Alcances
                .Where(a => a.EstablecimientoId is not null)
                .DistinctBy(a => a.EstablecimientoId)
                .Select(a => new EstablecimientoAsignadoDto(
                    a.EstablecimientoId!.Value,
                    a.Establecimiento?.Nombre ?? string.Empty))
                .OrderBy(a => a.Nombre)
                .ToList(),
            e.FechaCreacion, e.Version);

    /// <summary>Convierte un tipo de evento en su DTO.</summary>
    public static TipoEventoDto ADto(TipoEvento e) =>
        new(e.Id, e.EmpresaId, e.Nombre, e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte un tipo de tarea en su DTO.</summary>
    public static TipoTareaDto ADto(TipoTarea e) =>
        new(e.Id, e.EmpresaId, e.Nombre, e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte un insumo en su DTO.</summary>
    public static InsumoDto ADto(Insumo e) =>
        new(e.Id, e.EmpresaId, e.Nombre, e.Unidad, e.PrecioUnitario,
            e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte una máquina en su DTO.</summary>
    public static MaquinariaDto ADto(Maquinaria e) =>
        new(e.Id, e.EmpresaId, e.Nombre, e.Identificacion, e.CostoHora,
            e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte un contratista e incluye los datos de su usuario si existe.</summary>
    public static ContratistaDto ADto(Contratista e) =>
        new(e.Id, e.EmpresaId, e.Nombre, e.UsuarioId, e.Usuario?.Nombre,
            e.Usuario?.Email, e.Activo, e.FechaCreacion, e.Version);

    /// <summary>Convierte una fotografía en su DTO (sin exponer la ruta física).</summary>
    public static FotografiaDto ADto(Fotografia f) =>
        new(f.Id, f.EventoId, f.FechaCaptura, f.Latitud, f.Longitud, f.Archivo,
            f.Visible, f.MotivoOcultamiento, f.FechaCreacion, f.Version);

    /// <summary>
    /// Convierte un evento. Solo incluye las fotos visibles, de la más nueva
    /// a la más vieja.
    /// </summary>
    public static EventoDto ADto(Evento e) =>
        new(e.Id, e.EmpresaId, e.CampanaPotreroId, e.CampanaPotrero?.Potrero?.Nombre ?? string.Empty,
            e.TipoEventoId, e.TipoEvento?.Nombre ?? string.Empty, e.Fecha, e.Descripcion,
            e.Ubicacion, e.Latitud, e.Longitud, e.UsuarioId, e.Usuario?.Nombre,
            e.Estado, e.MotivoAnulacion, e.FechaCreacion, e.Version,
            e.Fotografias
                .Where(f => f.Visible)
                .OrderByDescending(f => f.FechaCaptura)
                .Select(ADto)
                .ToList());

    /// <summary>
    /// Convierte una tarea. Junta los insumos y la maquinaria en una sola lista
    /// de recursos y calcula quién es el ejecutor (usuario o contratista).
    /// </summary>
    public static TareaDto ADto(Tarea t)
    {
        var recursos = new List<TareaRecursoDto>();

        // Recursos de tipo insumo.
        recursos.AddRange(t.TareaInsumos.Select(ti => new TareaRecursoDto(
            TipoRecursoTarea.Insumo,
            ti.InsumoId,
            ti.Insumo?.Nombre ?? string.Empty,
            ti.Cantidad,
            ti.PrecioUnitario,
            ti.CostoTotal)));

        // Recursos de tipo maquinaria.
        recursos.AddRange(t.TareaMaquinarias.Select(tm => new TareaRecursoDto(
            TipoRecursoTarea.Maquinaria,
            tm.MaquinariaId,
            tm.Maquinaria?.Nombre ?? string.Empty,
            tm.Horas,
            tm.CostoHora,
            tm.CostoTotal)));

        // El ejecutor puede ser un usuario o un contratista; se expone uno solo.
        var ejecutorId = t.AsignadaAUsuarioId ?? t.AsignadaAContratistaId;
        var ejecutorNombre = t.AsignadaAUsuario?.Nombre ?? t.AsignadaAContratista?.Nombre;
        var ejecutorTipo = t.AsignadaAUsuarioId is not null
            ? "Usuario"
            : t.AsignadaAContratistaId is not null ? "Contratista" : null;

        return new TareaDto(
            t.Id, t.EmpresaId, t.CampanaPotreroId,
            t.CampanaPotrero?.Potrero?.Nombre ?? string.Empty,
            t.EventoId, t.TipoTareaId, t.TipoTarea?.Nombre ?? string.Empty,
            t.Descripcion, t.FechaPlanificada, t.FechaRealizacion, t.Resultado,
            t.FechaComprobacion, t.SolucionoProblema, ejecutorId, ejecutorNombre,
            ejecutorTipo, t.CreadaPor?.Nombre ?? t.CreadoPor, t.VerificadaPor?.Nombre,
            t.Estado, t.MotivoAnulacion, t.Costo, recursos, t.FechaCreacion, t.Version);
    }
}
