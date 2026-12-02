using ApiSiga.Core.Entidades;

namespace ApiSiga.Core.Repositorios;

/// <summary>Acceso a datos de usuarios y sus alcances por establecimiento.</summary>
public interface IRepositorioUsuarios
{
    /// <summary>Lista usuarios, opcionalmente incluyendo los inactivos.</summary>
    Task<IReadOnlyList<Usuario>> ListarAsync(
        Guid? empresaId,
        bool incluirInactivos,
        CancellationToken cancellationToken = default);

    /// <summary>Usuario con empresa, alcances y establecimientos para devolver DTOs.</summary>
    Task<Usuario?> ObtenerPorIdAsync(
        Guid id,
        bool conDetalle = true,
        CancellationToken cancellationToken = default);

    /// <summary>Usuario rastreado con sus alcances para editar y guardar cambios.</summary>
    Task<Usuario?> ObtenerParaEdicionAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>Busca un usuario por su correo (para el login).</summary>
    Task<Usuario?> ObtenerPorEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe una cuenta con ese correo.</summary>
    Task<bool> ExisteEmailAsync(
        string email,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta administradores generales activos distintos de <paramref name="excluirId"/>.
    /// Se usa para no dejar el sistema sin administrador general.
    /// </summary>
    Task<int> ContarAdministradoresGeneralesActivosAsync(
        Guid excluirId,
        CancellationToken cancellationToken = default);

    /// <summary>Marca un usuario nuevo para insertar.</summary>
    void Agregar(Usuario usuario);

    /// <summary>Marca un alcance por establecimiento nuevo para insertar.</summary>
    void AgregarAlcance(UsuarioAlcance alcance);

    /// <summary>Marca un alcance para eliminar.</summary>
    void EliminarAlcance(UsuarioAlcance alcance);
}
