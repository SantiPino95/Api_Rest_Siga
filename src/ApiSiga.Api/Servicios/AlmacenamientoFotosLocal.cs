using System.Security.Cryptography;
using ApiSiga.Core.Abstracciones;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace ApiSiga.Api.Servicios;

/// <summary>
/// Guarda las fotos en el disco del servidor. La base solo guarda la referencia
/// relativa y el hash de integridad.
/// </summary>
public sealed class AlmacenamientoFotosLocal : IAlmacenamientoFotos
{
    private readonly string _rutaBase;

    /// <summary>
    /// Resuelve la carpeta de fotos desde configuración (Almacenamiento:RutaFotos)
    /// o usa datos/fotos por defecto.
    /// </summary>
    public AlmacenamientoFotosLocal(
        IConfiguration configuracion,
        IWebHostEnvironment entorno)
    {
        var configurada = configuracion["Almacenamiento:RutaFotos"];
        var ruta = string.IsNullOrWhiteSpace(configurada)
            ? Path.Combine("datos", "fotos")
            : configurada;

        _rutaBase = Path.GetFullPath(
            Path.IsPathRooted(ruta)
                ? ruta
                : Path.Combine(entorno.ContentRootPath, ruta));
    }

    /// <summary>
    /// Guarda el archivo en una carpeta por empresa y evento, y devuelve la ruta
    /// relativa y el hash SHA-256 de integridad.
    /// </summary>
    public async Task<(string Archivo, string Hash)> GuardarAsync(
        Guid empresaId,
        Guid eventoId,
        Stream contenido,
        string nombreOriginal,
        CancellationToken cancellationToken = default)
    {
        var directorio = Path.Combine(
            _rutaBase, empresaId.ToString(), eventoId.ToString());

        Directory.CreateDirectory(directorio);

        var extension = Path.GetExtension(nombreOriginal).ToLowerInvariant();

        var nombre = $"{Guid.NewGuid():N}{extension}";
        var rutaCompleta = Path.Combine(directorio, nombre);

        using (var salida = File.Create(rutaCompleta))
        {
            await contenido.CopyToAsync(salida, cancellationToken);
        }

        string hash;
        using (var sha = SHA256.Create())
        using (var lectura = File.OpenRead(rutaCompleta))
        {
            var bytes = await sha.ComputeHashAsync(lectura, cancellationToken);
            hash = Convert.ToHexString(bytes).ToLowerInvariant();
        }

        var relativa = Path.GetRelativePath(_rutaBase, rutaCompleta)
            .Replace(Path.DirectorySeparatorChar, '/');

        return (relativa, hash);
    }

    /// <summary>
    /// Abre una foto para descargarla. Valida que la ruta no se escape de la
    /// carpeta base y que el archivo exista.
    /// </summary>
    public Task<Stream?> AbrirAsync(
        string archivo,
        CancellationToken cancellationToken = default)
    {
        var normalizado = archivo.Replace('/', Path.DirectorySeparatorChar);
        var ruta = Path.GetFullPath(Path.Combine(_rutaBase, normalizado));
        var baseCompleta = Path.GetFullPath(_rutaBase + Path.DirectorySeparatorChar);

        if (!ruta.StartsWith(baseCompleta, StringComparison.OrdinalIgnoreCase)
            || !File.Exists(ruta))
        {
            return Task.FromResult<Stream?>(null);
        }

        return Task.FromResult<Stream?>(
            new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read));
    }
}
