using ApiSiga.Contracts;
using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Core.Entidades;

/// <summary>
/// Campaña agrícola: agrupa un cultivo y varios potreros durante un período.
/// </summary>
public class Campana : EntidadEmpresa
{
    /// <summary>Nombre descriptivo de la campaña (por ejemplo "Soja 2026").</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Cultivo que se trabaja en la campaña.</summary>
    public Guid CultivoId { get; set; }

    /// <summary>Fecha en que comienza la campaña.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Fecha de cierre; nula mientras sigue abierta.</summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>Estado general de la campaña.</summary>
    public EstadoCampana Estado { get; set; } = EstadoCampana.Planificada;

    public Empresa Empresa { get; set; } = null!;
    public Cultivo Cultivo { get; set; } = null!;

    /// <summary>Potreros incluidos en la campaña.</summary>
    public ICollection<CampanaPotrero> CampanaPotreros { get; set; } = [];
}

/// <summary>Asignación de un potrero a una campaña, con su propio ciclo y estado.</summary>
public class CampanaPotrero : EntidadEmpresa
{
    /// <summary>Campaña a la que pertenece esta asignación.</summary>
    public Guid CampanaId { get; set; }

    /// <summary>Potrero asignado.</summary>
    public Guid PotreroId { get; set; }

    /// <summary>Inicio del ciclo de este potrero dentro de la campaña.</summary>
    public DateTime FechaInicio { get; set; }

    /// <summary>Cierre del ciclo; nulo mientras sigue abierto.</summary>
    public DateTime? FechaFin { get; set; }

    /// <summary>Estado independiente del potrero (puede cerrarse antes que la campaña).</summary>
    public EstadoCampana Estado { get; set; } = EstadoCampana.Planificada;

    public Empresa Empresa { get; set; } = null!;
    public Campana Campana { get; set; } = null!;
    public Potrero Potrero { get; set; } = null!;

    /// <summary>Eventos registrados en este potrero de campaña.</summary>
    public ICollection<Evento> Eventos { get; set; } = [];

    /// <summary>Tareas planificadas/ejecutadas en este potrero de campaña.</summary>
    public ICollection<Tarea> Tareas { get; set; } = [];
}
