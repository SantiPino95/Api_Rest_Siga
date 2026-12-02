using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Core.Entidades;

/// <summary>Cultivo configurado por una empresa (soja, trigo, maíz, etc.).</summary>
public class Cultivo : EntidadEmpresa
{
    /// <summary>Nombre del cultivo.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Si está inactivo no se ofrece para nuevas campañas.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;

    /// <summary>Campañas que usan este cultivo.</summary>
    public ICollection<Campana> Campanas { get; set; } = [];
}

/// <summary>Tipo de evento configurable (Siembra, Aplicación, Cosecha, etc.).</summary>
public class TipoEvento : EntidadEmpresa
{
    /// <summary>Nombre visible del tipo de evento.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Si está inactivo no se ofrece al registrar eventos.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;

    /// <summary>Eventos que usan este tipo.</summary>
    public ICollection<Evento> Eventos { get; set; } = [];
}

/// <summary>Tipo de tarea configurable (Pulverización, Fertilización, Cosecha, etc.).</summary>
public class TipoTarea : EntidadEmpresa
{
    /// <summary>Nombre visible del tipo de tarea.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Si está inactivo no se ofrece al crear tareas.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;

    /// <summary>Tareas que usan este tipo.</summary>
    public ICollection<Tarea> Tareas { get; set; } = [];
}

/// <summary>Insumo usado en las tareas (semilla, fertilizante, agroquímico, etc.).</summary>
public class Insumo : EntidadEmpresa
{
    /// <summary>Nombre del insumo.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Unidad de medida (litro, kilo, unidad, etc.).</summary>
    public string Unidad { get; set; } = "unidad";

    /// <summary>Precio por unidad; se congela al usarlo en una tarea.</summary>
    public decimal? PrecioUnitario { get; set; }

    /// <summary>Si está inactivo no se ofrece para nuevas tareas.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;

    /// <summary>Usos de este insumo en tareas.</summary>
    public ICollection<TareaInsumo> TareaInsumos { get; set; } = [];
}

/// <summary>Máquina o implemento agrícola con un costo por hora.</summary>
public class Maquinaria : EntidadEmpresa
{
    /// <summary>Nombre o descripción de la máquina.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Patente, número interno u otra identificación.</summary>
    public string? Identificacion { get; set; }

    /// <summary>Costo de uso por hora; se congela al usarlo en una tarea.</summary>
    public decimal? CostoHora { get; set; }

    /// <summary>Si está inactiva no se ofrece para nuevas tareas.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;

    /// <summary>Usos de esta máquina en tareas.</summary>
    public ICollection<TareaMaquinaria> TareaMaquinarias { get; set; } = [];
}
