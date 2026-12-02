using ApiSiga.Contracts.Insumos;
using ApiSiga.Contracts.Maquinaria;

namespace ApiSiga.Core.Servicios;

/// <summary>Gestión de insumos de una empresa.</summary>
public interface IServicioInsumos
{
    Task<IReadOnlyList<InsumoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default);

    Task<InsumoDto> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);
    Task<InsumoDto> CrearAsync(CrearInsumoDto dto, CancellationToken cancellationToken = default);
    Task<InsumoDto> ActualizarAsync(Guid id, ActualizarInsumoDto dto, CancellationToken cancellationToken = default);

    /// <summary>Desactiva un insumo (baja lógica).</summary>
    Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>Gestión de maquinaria de una empresa.</summary>
public interface IServicioMaquinaria
{
    Task<IReadOnlyList<MaquinariaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivas = false,
        CancellationToken cancellationToken = default);

    Task<MaquinariaDto> ObtenerAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MaquinariaDto> CrearAsync(CrearMaquinariaDto dto, CancellationToken cancellationToken = default);
    Task<MaquinariaDto> ActualizarAsync(Guid id, ActualizarMaquinariaDto dto, CancellationToken cancellationToken = default);

    /// <summary>Desactiva una máquina (baja lógica).</summary>
    Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default);
}
