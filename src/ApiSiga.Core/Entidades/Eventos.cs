using ApiSiga.Contracts;
using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Core.Entidades;

/// <summary>Evento de campo registrado en un potrero de campaña.</summary>
public class Evento : EntidadEmpresa
{
    /// <summary>Potrero de campaña donde ocurrió el evento.</summary>
    public Guid CampanaPotreroId { get; set; }

    /// <summary>Tipo de evento (Siembra, Aplicación, etc.).</summary>
    public Guid TipoEventoId { get; set; }

    /// <summary>Usuario que registró el evento.</summary>
    public Guid UsuarioId { get; set; }

    /// <summary>Fecha en que ocurrió el evento.</summary>
    public DateTime Fecha { get; set; }

    /// <summary>Latitud del lugar (opcional).</summary>
    public double? Latitud { get; set; }

    /// <summary>Longitud del lugar (opcional).</summary>
    public double? Longitud { get; set; }

    /// <summary>Descripción libre del evento.</summary>
    public string? Descripcion { get; set; }

    /// <summary>Ubicación como texto (opcional).</summary>
    public string? Ubicacion { get; set; }

    /// <summary>Estado del evento: registrado o anulado.</summary>
    public EstadoEvento Estado { get; set; } = EstadoEvento.Registrado;

    /// <summary>Motivo de la anulación, si corresponde.</summary>
    public string? MotivoAnulacion { get; set; }

    public Empresa Empresa { get; set; } = null!;
    public CampanaPotrero CampanaPotrero { get; set; } = null!;
    public TipoEvento TipoEvento { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;

    /// <summary>Fotos adjuntas al evento.</summary>
    public ICollection<Fotografia> Fotografias { get; set; } = [];

    /// <summary>Tareas que se originaron en este evento.</summary>
    public ICollection<Tarea> Tareas { get; set; } = [];
}

/// <summary>Foto inmutable del evento. Ocultarla no la borra.</summary>
public class Fotografia : EntidadEmpresa
{
    /// <summary>Evento al que pertenece la foto.</summary>
    public Guid EventoId { get; set; }

    /// <summary>Usuario que tomó/subió la foto.</summary>
    public Guid UsuarioId { get; set; }

    /// <summary>Fecha y hora en que se capturó la foto.</summary>
    public DateTime FechaCaptura { get; set; }

    /// <summary>Latitud donde se tomó la foto (opcional).</summary>
    public double? Latitud { get; set; }

    /// <summary>Longitud donde se tomó la foto (opcional).</summary>
    public double? Longitud { get; set; }

    /// <summary>Ruta relativa del archivo dentro del almacenamiento.</summary>
    public string Archivo { get; set; } = string.Empty;

    /// <summary>Hash para verificar que el archivo no fue alterado.</summary>
    public string Hash { get; set; } = string.Empty;

    /// <summary>Si es false, la foto no se muestra pero sigue guardada.</summary>
    public bool Visible { get; set; } = true;

    /// <summary>Motivo por el que se ocultó la foto.</summary>
    public string? MotivoOcultamiento { get; set; }

    public Empresa Empresa { get; set; } = null!;
    public Evento Evento { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
