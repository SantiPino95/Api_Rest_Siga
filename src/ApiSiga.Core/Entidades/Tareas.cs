using ApiSiga.Contracts;
using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Core.Entidades;

/// <summary>
/// Tarea a realizar en un potrero de campaña. Ciclo de vida:
/// Planificada → Asignada → Realizada → Verificada (anulable antes de verificar).
/// </summary>
public class Tarea : EntidadEmpresa
{
    /// <summary>Potrero de campaña donde se realiza la tarea.</summary>
    public Guid CampanaPotreroId { get; set; }

    /// <summary>Evento que originó la tarea, si corresponde.</summary>
    public Guid? EventoId { get; set; }

    /// <summary>Tipo de tarea (Pulverización, Fertilización, etc.).</summary>
    public Guid TipoTareaId { get; set; }

    /// <summary>Descripción o instrucciones de la tarea.</summary>
    public string? Descripcion { get; set; }

    /// <summary>Estado actual dentro del ciclo de vida.</summary>
    public EstadoTarea Estado { get; set; } = EstadoTarea.Planificada;

    /// <summary>Usuario que creó la tarea.</summary>
    public Guid CreadaPorUsuarioId { get; set; }

    /// <summary>Usuario asignado para ejecutarla (alternativo al contratista).</summary>
    public Guid? AsignadaAUsuarioId { get; set; }

    /// <summary>Contratista asignado para ejecutarla (alternativo al usuario).</summary>
    public Guid? AsignadaAContratistaId { get; set; }

    /// <summary>Fecha en que se planificó realizar la tarea.</summary>
    public DateTime? FechaPlanificada { get; set; }

    /// <summary>Fecha en que realmente se realizó.</summary>
    public DateTime? FechaRealizacion { get; set; }

    /// <summary>Resultado informado por el ejecutor.</summary>
    public string? Resultado { get; set; }

    /// <summary>Indica si la tarea resolvió el problema que la originó.</summary>
    public bool? SolucionoProblema { get; set; }

    /// <summary>Fecha en que el responsable verificó la tarea.</summary>
    public DateTime? FechaComprobacion { get; set; }

    /// <summary>Usuario que verificó la tarea.</summary>
    public Guid? VerificadaPorUsuarioId { get; set; }

    /// <summary>Costo total calculado a partir de insumos y maquinaria usados.</summary>
    public decimal? Costo { get; set; }

    /// <summary>Motivo de la anulación, si la tarea fue anulada.</summary>
    public string? MotivoAnulacion { get; set; }

    public Empresa Empresa { get; set; } = null!;
    public CampanaPotrero CampanaPotrero { get; set; } = null!;
    public Evento? Evento { get; set; }
    public TipoTarea TipoTarea { get; set; } = null!;
    public Usuario CreadaPor { get; set; } = null!;
    public Usuario? AsignadaAUsuario { get; set; }
    public Contratista? AsignadaAContratista { get; set; }
    public Usuario? VerificadaPor { get; set; }

    /// <summary>Insumos consumidos por la tarea.</summary>
    public ICollection<TareaInsumo> TareaInsumos { get; set; } = [];

    /// <summary>Maquinaria utilizada por la tarea.</summary>
    public ICollection<TareaMaquinaria> TareaMaquinarias { get; set; } = [];
}

/// <summary>Insumo usado en una tarea, con el precio congelado al momento de la carga.</summary>
public class TareaInsumo : EntidadEmpresa
{
    /// <summary>Tarea que consumió el insumo.</summary>
    public Guid TareaId { get; set; }

    /// <summary>Insumo consumido.</summary>
    public Guid InsumoId { get; set; }

    /// <summary>Cantidad usada (en la unidad del insumo).</summary>
    public decimal Cantidad { get; set; }

    /// <summary>Precio unitario al momento del uso (queda congelado).</summary>
    public decimal? PrecioUnitario { get; set; }

    /// <summary>Costo total de este insumo (cantidad × precio).</summary>
    public decimal? CostoTotal { get; set; }

    public Empresa Empresa { get; set; } = null!;
    public Tarea Tarea { get; set; } = null!;
    public Insumo Insumo { get; set; } = null!;
}

/// <summary>Maquinaria usada en una tarea, con el costo por hora congelado.</summary>
public class TareaMaquinaria : EntidadEmpresa
{
    /// <summary>Tarea que usó la máquina.</summary>
    public Guid TareaId { get; set; }

    /// <summary>Máquina utilizada.</summary>
    public Guid MaquinariaId { get; set; }

    /// <summary>Horas de uso.</summary>
    public decimal Horas { get; set; }

    /// <summary>Costo por hora al momento del uso (queda congelado).</summary>
    public decimal? CostoHora { get; set; }

    /// <summary>Costo total de la máquina (horas × costo por hora).</summary>
    public decimal? CostoTotal { get; set; }

    public Empresa Empresa { get; set; } = null!;
    public Tarea Tarea { get; set; } = null!;
    public Maquinaria Maquinaria { get; set; } = null!;
}
