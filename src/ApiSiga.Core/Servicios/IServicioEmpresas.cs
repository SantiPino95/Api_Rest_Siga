using ApiSiga.Contracts.Empresas;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de empresas (solo el administrador general puede crearlas).</summary>
public interface IServicioEmpresas
{
    Task<IReadOnlyList<EmpresaDto>> ListarAsync(
        bool incluirInactivas = false,
        CancellationToken cancellationToken = default);

    Task<EmpresaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<EmpresaDto> CrearAsync(
        CrearEmpresaDto dto,
        CancellationToken cancellationToken = default);

    Task<EmpresaDto> ActualizarAsync(
        Guid id,
        ActualizarEmpresaDto dto,
        CancellationToken cancellationToken = default);

    /// <summary>Desactiva una empresa (baja lógica).</summary>
    Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
