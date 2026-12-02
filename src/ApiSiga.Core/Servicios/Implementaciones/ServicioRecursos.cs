using ApiSiga.Contracts.Insumos;
using ApiSiga.Contracts.Maquinaria;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;
using ApiSiga.Core.Servicios.Comun;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de insumos. Cada empresa tiene su lista y el nombre es
/// único dentro de ella.
/// </summary>
public sealed class ServicioInsumos : IServicioInsumos
{
    private readonly IRepositorioInsumos _insumos;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioInsumos(
        IRepositorioInsumos insumos,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _insumos = insumos;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista los insumos visibles para el usuario.</summary>
    public async Task<IReadOnlyList<InsumoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Insumos);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);
        var insumos = await _insumos.ListarAsync(filtro, incluirInactivos, cancellationToken);

        return insumos.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un insumo o lanza 404.</summary>
    public async Task<InsumoDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Insumos);

        var insumo = await _insumos.ObtenerPorIdAsync(id, cancellationToken);

        return insumo is null
            ? throw new ErrorNoEncontrado("El insumo no existe.")
            : Mapeos.ADto(insumo);
    }

    /// <summary>Crea un insumo validando empresa activa y nombre único.</summary>
    public async Task<InsumoDto> CrearAsync(
        CrearInsumoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Insumos);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);
        await ReglasDeUsuarios.ExigirEmpresaActivaAsync(_empresas, empresaId, cancellationToken);

        var nombre = dto.Nombre.Trim();
        if (await _insumos.ExisteNombreAsync(empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un insumo con ese nombre en la empresa.");
        }

        var insumo = new Insumo
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            Unidad = dto.Unidad.Trim(),
            PrecioUnitario = dto.PrecioUnitario,
            Activo = true
        };

        _insumos.Agregar(insumo);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(insumo);
    }

    /// <summary>Actualiza un insumo validando versión y nombre único.</summary>
    public async Task<InsumoDto> ActualizarAsync(
        Guid id,
        ActualizarInsumoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Insumos);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var insumo = await _insumos.ObtenerPorIdAsync(id, cancellationToken);
        if (insumo is null)
        {
            throw new ErrorNoEncontrado("El insumo no existe.");
        }

        if (insumo.Version != dto.Version)
        {
            throw new ErrorDeConflicto("El insumo fue modificado por otro usuario. Recargá los datos.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _insumos.ExisteNombreAsync(insumo.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otro insumo con ese nombre en la empresa.");
        }

        insumo.Nombre = nombre;
        insumo.Unidad = dto.Unidad.Trim();
        insumo.PrecioUnitario = dto.PrecioUnitario;
        insumo.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(insumo);
    }

    /// <summary>Desactiva un insumo (baja lógica).</summary>
    public async Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Insumos);

        var insumo = await _insumos.ObtenerPorIdAsync(id, cancellationToken);
        if (insumo is null)
        {
            throw new ErrorNoEncontrado("El insumo no existe.");
        }

        if (!insumo.Activo)
        {
            return;
        }

        insumo.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}

/// <summary>
/// Lógica de negocio de maquinaria. Cada empresa tiene su lista y el nombre es
/// único dentro de ella.
/// </summary>
public sealed class ServicioMaquinaria : IServicioMaquinaria
{
    private readonly IRepositorioMaquinaria _maquinarias;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioMaquinaria(
        IRepositorioMaquinaria maquinarias,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _maquinarias = maquinarias;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista las máquinas visibles para el usuario.</summary>
    public async Task<IReadOnlyList<MaquinariaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivas = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Maquinaria);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);
        var maquinarias = await _maquinarias.ListarAsync(filtro, incluirInactivas, cancellationToken);

        return maquinarias.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene una máquina o lanza 404.</summary>
    public async Task<MaquinariaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Maquinaria);

        var maquinaria = await _maquinarias.ObtenerPorIdAsync(id, cancellationToken);

        return maquinaria is null
            ? throw new ErrorNoEncontrado("La maquinaria no existe.")
            : Mapeos.ADto(maquinaria);
    }

    /// <summary>Crea una máquina validando empresa activa y nombre único.</summary>
    public async Task<MaquinariaDto> CrearAsync(
        CrearMaquinariaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Maquinaria);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);
        await ReglasDeUsuarios.ExigirEmpresaActivaAsync(_empresas, empresaId, cancellationToken);

        var nombre = dto.Nombre.Trim();
        if (await _maquinarias.ExisteNombreAsync(empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe una maquinaria con ese nombre en la empresa.");
        }

        var maquinaria = new Maquinaria
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            Identificacion = Limpiar(dto.Identificacion),
            CostoHora = dto.CostoHora,
            Activo = true
        };

        _maquinarias.Agregar(maquinaria);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(maquinaria);
    }

    /// <summary>Actualiza una máquina validando versión y nombre único.</summary>
    public async Task<MaquinariaDto> ActualizarAsync(
        Guid id,
        ActualizarMaquinariaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Maquinaria);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var maquinaria = await _maquinarias.ObtenerPorIdAsync(id, cancellationToken);
        if (maquinaria is null)
        {
            throw new ErrorNoEncontrado("La maquinaria no existe.");
        }

        if (maquinaria.Version != dto.Version)
        {
            throw new ErrorDeConflicto("La maquinaria fue modificada por otro usuario. Recargá los datos.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _maquinarias.ExisteNombreAsync(maquinaria.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otra maquinaria con ese nombre en la empresa.");
        }

        maquinaria.Nombre = nombre;
        maquinaria.Identificacion = Limpiar(dto.Identificacion);
        maquinaria.CostoHora = dto.CostoHora;
        maquinaria.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(maquinaria);
    }

    /// <summary>Desactiva una máquina (baja lógica).</summary>
    public async Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Maquinaria);

        var maquinaria = await _maquinarias.ObtenerPorIdAsync(id, cancellationToken);
        if (maquinaria is null)
        {
            throw new ErrorNoEncontrado("La maquinaria no existe.");
        }

        if (!maquinaria.Activo)
        {
            return;
        }

        maquinaria.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>Convierte un texto vacío o solo espacios en null; recorta el resto.</summary>
    private static string? Limpiar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
