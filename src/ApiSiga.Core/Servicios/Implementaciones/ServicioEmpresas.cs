using ApiSiga.Contracts.Empresas;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de empresas. Solo el administrador general puede crear y
/// editar empresas; el resto de los roles únicamente puede consultarlas.
/// </summary>
public sealed class ServicioEmpresas : IServicioEmpresas
{
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioEmpresas(
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Devuelve todas las empresas visibles para el usuario.</summary>
    public async Task<IReadOnlyList<EmpresaDto>> ListarAsync(
        bool incluirInactivas = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Empresas);

        var empresas = await _empresas.ListarAsync(incluirInactivas, cancellationToken);
        return empresas.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Devuelve una empresa o lanza 404 si no existe.</summary>
    public async Task<EmpresaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Empresas);

        var empresa = await _empresas.ObtenerPorIdAsync(id, cancellationToken);

        return empresa is null
            ? throw new ErrorNoEncontrado("La empresa no existe.")
            : Mapeos.ADto(empresa);
    }

    /// <summary>Crea una empresa; el nombre debe ser único.</summary>
    public async Task<EmpresaDto> CrearAsync(
        CrearEmpresaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Empresas);

        var nombre = dto.Nombre.Trim();

        // El nombre de la empresa no se puede repetir.
        if (await _empresas.ExisteNombreAsync(nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe una empresa con ese nombre.");
        }

        var empresa = new Empresa
        {
            Nombre = nombre,
            RazonSocial = dto.RazonSocial?.Trim(),
            Activo = true
        };

        _empresas.Agregar(empresa);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(empresa);
    }

    /// <summary>Actualiza una empresa validando versión y unicidad del nombre.</summary>
    public async Task<EmpresaDto> ActualizarAsync(
        Guid id,
        ActualizarEmpresaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Empresas);

        // El id de la ruta y el del cuerpo deben coincidir.
        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var empresa = await _empresas.ObtenerPorIdAsync(id, cancellationToken);

        if (empresa is null)
        {
            throw new ErrorNoEncontrado("La empresa no existe.");
        }

        // Concurrencia optimista: si otro usuario ya la modificó, se rechaza.
        if (empresa.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La empresa fue modificada por otro usuario. Recargá los datos.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _empresas.ExisteNombreAsync(nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otra empresa con ese nombre.");
        }

        empresa.Nombre = nombre;

        // null significa "no modificar"; una cadena vacía sí limpia la razón social.
        if (dto.RazonSocial is not null)
        {
            empresa.RazonSocial = dto.RazonSocial.Trim();
        }

        empresa.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(empresa);
    }

    /// <summary>Desactiva una empresa (baja lógica). Si ya estaba inactiva, no hace nada.</summary>
    public async Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Empresas);

        var empresa = await _empresas.ObtenerPorIdAsync(id, cancellationToken);

        if (empresa is null)
        {
            throw new ErrorNoEncontrado("La empresa no existe.");
        }

        if (!empresa.Activo)
        {
            return;
        }

        empresa.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}
