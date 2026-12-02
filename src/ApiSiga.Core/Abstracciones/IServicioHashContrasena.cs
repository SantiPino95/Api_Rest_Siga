namespace ApiSiga.Core.Abstracciones;

/// <summary>Hash de contraseñas. La implementación concreta vive en Infrastructure.</summary>
public interface IServicioHashContrasena
{
    string Hashear(string contrasena);
    bool Verificar(string contrasena, string hash);
}
