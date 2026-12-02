using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Core.Entidades;

/// <summary>
/// Empresa agropecuaria. Es la raíz del aislamiento multi-empresa: casi todos
/// los datos cuelgan de una empresa.
/// </summary>
public class Empresa : EntidadBase
{
    /// <summary>Nombre corto de la empresa.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Razón social completa; puede quedar vacía.</summary>
    public string? RazonSocial { get; set; }

    /// <summary>Si está inactiva no se permite operar con ella.</summary>
    public bool Activo { get; set; } = true;

    public ICollection<Establecimiento> Establecimientos { get; set; } = [];
    public ICollection<Usuario> Usuarios { get; set; } = [];
    public ICollection<Contratista> Contratistas { get; set; } = [];
    public ICollection<Cultivo> Cultivos { get; set; } = [];
    public ICollection<Campana> Campanas { get; set; } = [];
}

/// <summary>Establecimiento rural de una empresa; agrupa potreros.</summary>
public class Establecimiento : EntidadEmpresa
{
    /// <summary>Nombre del establecimiento.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Ubicación descriptiva (zona, ruta, coordenadas, etc.).</summary>
    public string? Ubicacion { get; set; }

    /// <summary>Responsables del establecimiento (texto libre).</summary>
    public string? Responsables { get; set; }

    /// <summary>Superficie total en hectáreas.</summary>
    public double? SuperficieHa { get; set; }

    /// <summary>Si está inactivo no se ofrecen sus potreros para nuevas campañas.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;

    /// <summary>Potreros que pertenecen al establecimiento.</summary>
    public ICollection<Potrero> Potreros { get; set; } = [];
}

/// <summary>Parcela dentro de un establecimiento; unidad sobre la que se registra actividad.</summary>
public class Potrero : EntidadEmpresa
{
    /// <summary>Establecimiento al que pertenece.</summary>
    public Guid EstablecimientoId { get; set; }

    /// <summary>Nombre o número del potrero.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Superficie del potrero en hectáreas.</summary>
    public double? SuperficieHa { get; set; }

    /// <summary>Descripción de los límites del potrero.</summary>
    public string? Limites { get; set; }

    /// <summary>Si está inactivo no se puede incluir en nuevas campañas.</summary>
    public bool Activo { get; set; } = true;

    public Empresa Empresa { get; set; } = null!;
    public Establecimiento Establecimiento { get; set; } = null!;

    /// <summary>Asignaciones de este potrero a distintas campañas.</summary>
    public ICollection<CampanaPotrero> CampanaPotreros { get; set; } = [];
}
