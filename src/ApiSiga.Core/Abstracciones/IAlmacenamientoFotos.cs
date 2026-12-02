namespace ApiSiga.Core.Abstracciones;

/// <summary>
/// Guarda los binarios de las fotografías fuera de la base.
/// La base solo conserva la referencia relativa y el hash de integridad.
/// </summary>
public interface IAlmacenamientoFotos
{
    /// <summary>
    /// Guarda el contenido de la foto y devuelve la ruta relativa del archivo
    /// y su hash de integridad.
    /// </summary>
    Task<(string Archivo, string Hash)> GuardarAsync(
        Guid empresaId,
        Guid eventoId,
        Stream contenido,
        string nombreOriginal,
        CancellationToken cancellationToken = default);

    /// <summary>Abre un archivo guardado para leerlo; devuelve null si no existe.</summary>
    Task<Stream?> AbrirAsync(string archivo, CancellationToken cancellationToken = default);
}
