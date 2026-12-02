using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de fotografías de eventos.</summary>
public interface IRepositorioFotografias
{
    /// <summary>Obtiene una foto concreta de un evento.</summary>
    Task<Fotografia?> ObtenerAsync(
        Guid eventoId,
        Guid fotografiaId,
        CancellationToken cancellationToken = default);

    /// <summary>Marca una foto nueva para insertar.</summary>
    void Agregar(Fotografia fotografia);
}
