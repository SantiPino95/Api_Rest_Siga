using ApiSiga.Contracts.Establecimientos;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de establecimientos. Pertenecen a una empresa y agrupan
/// potreros; su nombre es único dentro de la empresa.
/// </summary>
public sealed class ServicioEstablecimientos : IServicioEstablecimientos
{
    private readonly IRepositorioEstablecimientos _establecimientos;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioEstablecimientos(
        IRepositorioEstablecimientos establecimientos,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _establecimientos = establecimientos;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista los establecimientos visibles para el usuario.</summary>
    public async Task<IReadOnlyList<EstablecimientoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Establecimientos);

        var filtroEmpresa = _usuario.ResolverEmpresaFiltro(empresaId);
        var establecimientos = await _establecimientos.ListarAsync(
            filtroEmpresa, incluirInactivos, cancellationToken);

        return establecimientos.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un establecimiento (con su empresa) o lanza 404.</summary>
    public async Task<EstablecimientoDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Establecimientos);

        var establecimiento = await _establecimientos.ObtenerPorIdAsync(
            id, incluirEmpresa: true, cancellationToken);

        return establecimiento is null
            ? throw new ErrorNoEncontrado("El establecimiento no existe.")
            : Mapeos.ADto(establecimiento);
    }

    /// <summary>Crea un establecimiento validando empresa activa y nombre único.</summary>
    public async Task<EstablecimientoDto> CrearAsync(
        CrearEstablecimientoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Establecimientos);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);

        var empresa = await _empresas.ObtenerPorIdAsync(empresaId, cancellationToken);

        if (empresa is null)
        {
            throw new ErrorNoEncontrado("La empresa no existe.");
        }

        if (!empresa.Activo)
        {
            throw new ErrorDeConflicto("No se pueden crear establecimientos en una empresa inactiva.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _establecimientos.ExisteNombreAsync(
                empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un establecimiento con ese nombre en la empresa.");
        }

        var establecimiento = new Establecimiento
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            Ubicacion = dto.Ubicacion?.Trim(),
            Responsables = dto.Responsables?.Trim(),
            SuperficieHa = dto.SuperficieHa,
            Activo = true,
            Empresa = empresa
        };

        _establecimientos.Agregar(establecimiento);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(establecimiento);
    }

    /// <summary>Actualiza un establecimiento validando versión y nombre único.</summary>
    public async Task<EstablecimientoDto> ActualizarAsync(
        Guid id,
        ActualizarEstablecimientoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Establecimientos);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var establecimiento = await _establecimientos.ObtenerPorIdAsync(
            id, incluirEmpresa: true, cancellationToken);

        if (establecimiento is null)
        {
            throw new ErrorNoEncontrado("El establecimiento no existe.");
        }

        if (establecimiento.Version != dto.Version)
        {
            throw new ErrorDeConflicto(
                "El establecimiento fue modificado por otro usuario. Recargá los datos.");
        }

        // No se puede reactivar si la empresa está inactiva.
        if (dto.Activo && !establecimiento.Empresa.Activo)
        {
            throw new ErrorDeConflicto(
                "No se puede activar un establecimiento de una empresa inactiva.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _establecimientos.ExisteNombreAsync(
                establecimiento.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto(
                "Ya existe otro establecimiento con ese nombre en la empresa.");
        }

        establecimiento.Nombre = nombre;
        establecimiento.Ubicacion = dto.Ubicacion?.Trim();
        establecimiento.Responsables = dto.Responsables?.Trim();
        establecimiento.SuperficieHa = dto.SuperficieHa;
        establecimiento.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(establecimiento);
    }

    /// <summary>Desactiva un establecimiento (baja lógica).</summary>
    public async Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Establecimientos);

        var establecimiento = await _establecimientos.ObtenerPorIdAsync(
            id, incluirEmpresa: false, cancellationToken);

        if (establecimiento is null)
        {
            throw new ErrorNoEncontrado("El establecimiento no existe.");
        }

        if (!establecimiento.Activo)
        {
            return;
        }

        establecimiento.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}
