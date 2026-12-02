using System.Security.Cryptography;
using ApiSiga.Core.Abstracciones;

namespace ApiSiga.Infrastructure.Seguridad;

/// <summary>
/// Guarda las contraseñas de forma segura usando PBKDF2-SHA256 con una "sal"
/// aleatoria. Formato del texto guardado: iteraciones.salt.hash
/// Nunca se guarda la contraseña original.
/// </summary>
public sealed class ServicioHashContrasena : IServicioHashContrasena
{
    // Cantidad de repeticiones del algoritmo: más iteraciones = más difícil de atacar.
    private const int Iteraciones = 120_000;
    private const int TamanoHash = 32;
    private const int TamanoSalt = 16;

    /// <summary>Convierte una contraseña en su hash seguro.</summary>
    public string Hashear(string contrasena)
    {
        // La sal es distinta para cada contraseña, aunque el texto sea igual.
        var salt = RandomNumberGenerator.GetBytes(TamanoSalt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            contrasena, salt, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);

        return $"{Iteraciones}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    /// <summary>
    /// Verifica si una contraseña coincide con el hash guardado. Devuelve false
    /// si el formato es inválido o si no coincide.
    /// </summary>
    public bool Verificar(string contrasena, string hash)
    {
        // Se separan las tres partes guardadas: iteraciones, salt y hash.
        var partes = hash.Split('.');
        if (partes.Length != 3 || !int.TryParse(partes[0], out var iteraciones))
        {
            return false;
        }

        try
        {
            var salt = Convert.FromBase64String(partes[1]);
            var esperado = Convert.FromBase64String(partes[2]);
            var calculado = Rfc2898DeriveBytes.Pbkdf2(
                contrasena, salt, iteraciones, HashAlgorithmName.SHA256, esperado.Length);

            // FixedTimeEquals evita filtrar información por el tiempo de comparación.
            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
