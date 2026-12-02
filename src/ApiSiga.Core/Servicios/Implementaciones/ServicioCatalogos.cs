using ApiSiga.Contracts.Catalogos;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;
using ApiSiga.Core.Servicios.Comun;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de los tipos de evento. Son catálogos configurables por
/// empresa y el nombre es único dentro de ella.
/// </summary>
public sealed class ServicioTiposEvento : IServicioTiposEvento
{
    private readonly IRepositorioTiposEvento _tipos;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioTiposEvento(
        IRepositorioTiposEvento tipos,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _tipos = tipos;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista los tipos de evento visibles para el usuario.</summary>
    public async Task<IReadOnlyList<TipoEventoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Catalogos);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);
        var tipos = await _tipos.ListarAsync(filtro, incluirInactivos, cancellationToken);

        return tipos.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un tipo de evento o lanza 404.</summary>
    public async Task<TipoEventoDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Catalogos);

        var tipo = await _tipos.ObtenerPorIdAsync(id, cancellationToken);

        return tipo is null
            ? throw new ErrorNoEncontrado("El tipo de evento no existe.")
            : Mapeos.ADto(tipo);
    }

    /// <summary>Crea un tipo de evento validando empresa activa y nombre único.</summary>
    public async Task<TipoEventoDto> CrearAsync(
        CrearTipoEventoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Catalogos);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);
        await ReglasDeUsuarios.ExigirEmpresaActivaAsync(_empresas, empresaId, cancellationToken);

        var nombre = dto.Nombre.Trim();
        if (await _tipos.ExisteNombreAsync(empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un tipo de evento con ese nombre en la empresa.");
        }

        var tipo = new TipoEvento
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            Activo = true
        };

        _tipos.Agregar(tipo);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(tipo);
    }

    /// <summary>Actualiza un tipo de evento validando versión y nombre único.</summary>
    public async Task<TipoEventoDto> ActualizarAsync(
        Guid id,
        ActualizarTipoEventoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Catalogos);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var tipo = await _tipos.ObtenerPorIdAsync(id, cancellationToken);
        if (tipo is null)
        {
            throw new ErrorNoEncontrado("El tipo de evento no existe.");
        }

        if (tipo.Version != dto.Version)
        {
            throw new ErrorDeConflicto("El tipo de evento fue modificado por otro usuario. Recargá los datos.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _tipos.ExisteNombreAsync(tipo.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otro tipo de evento con ese nombre en la empresa.");
        }

        tipo.Nombre = nombre;
        tipo.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(tipo);
    }

    /// <summary>Desactiva un tipo de evento (baja lógica).</summary>
    public async Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Catalogos);

        var tipo = await _tipos.ObtenerPorIdAsync(id, cancellationToken);
        if (tipo is null)
        {
            throw new ErrorNoEncontrado("El tipo de evento no existe.");
        }

        if (!tipo.Activo)
        {
            return;
        }

        tipo.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}

/// <summary>
/// Lógica de negocio de los tipos de tarea. Igual que los tipos de evento,
/// son catálogos por empresa con nombre único.
/// </summary>
public sealed class ServicioTiposTarea : IServicioTiposTarea
{
    private readonly IRepositorioTiposTarea _tipos;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioTiposTarea(
        IRepositorioTiposTarea tipos,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _tipos = tipos;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista los tipos de tarea visibles para el usuario.</summary>
    public async Task<IReadOnlyList<TipoTareaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Catalogos);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);
        var tipos = await _tipos.ListarAsync(filtro, incluirInactivos, cancellationToken);

        return tipos.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un tipo de tarea o lanza 404.</summary>
    public async Task<TipoTareaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Catalogos);

        var tipo = await _tipos.ObtenerPorIdAsync(id, cancellationToken);

        return tipo is null
            ? throw new ErrorNoEncontrado("El tipo de tarea no existe.")
            : Mapeos.ADto(tipo);
    }

    /// <summary>Crea un tipo de tarea validando empresa activa y nombre único.</summary>
    public async Task<TipoTareaDto> CrearAsync(
        CrearTipoTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Catalogos);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);
        await ReglasDeUsuarios.ExigirEmpresaActivaAsync(_empresas, empresaId, cancellationToken);

        var nombre = dto.Nombre.Trim();
        if (await _tipos.ExisteNombreAsync(empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un tipo de tarea con ese nombre en la empresa.");
        }

        var tipo = new TipoTarea
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            Activo = true
        };

        _tipos.Agregar(tipo);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(tipo);
    }

    /// <summary>Actualiza un tipo de tarea validando versión y nombre único.</summary>
    public async Task<TipoTareaDto> ActualizarAsync(
        Guid id,
        ActualizarTipoTareaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Catalogos);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var tipo = await _tipos.ObtenerPorIdAsync(id, cancellationToken);
        if (tipo is null)
        {
            throw new ErrorNoEncontrado("El tipo de tarea no existe.");
        }

        if (tipo.Version != dto.Version)
        {
            throw new ErrorDeConflicto("El tipo de tarea fue modificado por otro usuario. Recargá los datos.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _tipos.ExisteNombreAsync(tipo.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otro tipo de tarea con ese nombre en la empresa.");
        }

        tipo.Nombre = nombre;
        tipo.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(tipo);
    }

    /// <summary>Desactiva un tipo de tarea (baja lógica).</summary>
    public async Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Catalogos);

        var tipo = await _tipos.ObtenerPorIdAsync(id, cancellationToken);
        if (tipo is null)
        {
            throw new ErrorNoEncontrado("El tipo de tarea no existe.");
        }

        if (!tipo.Activo)
        {
            return;
        }

        tipo.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}
