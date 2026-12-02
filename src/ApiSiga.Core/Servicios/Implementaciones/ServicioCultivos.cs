using ApiSiga.Contracts.Cultivos;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de cultivos. Cada empresa tiene su propia lista y el
/// nombre es único dentro de ella.
/// </summary>
public sealed class ServicioCultivos : IServicioCultivos
{
    private readonly IRepositorioCultivos _cultivos;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioCultivos(
        IRepositorioCultivos cultivos,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _cultivos = cultivos;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista los cultivos visibles según la empresa del usuario.</summary>
    public async Task<IReadOnlyList<CultivoDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Cultivos);

        // La empresa del token manda; solo el admin general filtra por otra.
        var filtroEmpresa = _usuario.ResolverEmpresaFiltro(empresaId);
        var cultivos = await _cultivos.ListarAsync(
            filtroEmpresa, incluirInactivos, cancellationToken);

        return cultivos.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un cultivo o lanza 404 si no existe.</summary>
    public async Task<CultivoDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Cultivos);

        var cultivo = await _cultivos.ObtenerPorIdAsync(id, cancellationToken);

        return cultivo is null
            ? throw new ErrorNoEncontrado("El cultivo no existe.")
            : Mapeos.ADto(cultivo);
    }

    /// <summary>Crea un cultivo validando empresa activa y nombre único.</summary>
    public async Task<CultivoDto> CrearAsync(
        CrearCultivoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Cultivos);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);

        var empresa = await _empresas.ObtenerPorIdAsync(empresaId, cancellationToken);

        if (empresa is null)
        {
            throw new ErrorNoEncontrado("La empresa no existe.");
        }

        if (!empresa.Activo)
        {
            throw new ErrorDeConflicto("No se pueden crear cultivos en una empresa inactiva.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _cultivos.ExisteNombreAsync(empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un cultivo con ese nombre en la empresa.");
        }

        var cultivo = new Cultivo
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            Activo = true
        };

        _cultivos.Agregar(cultivo);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(cultivo);
    }

    /// <summary>Actualiza un cultivo validando versión y nombre único.</summary>
    public async Task<CultivoDto> ActualizarAsync(
        Guid id,
        ActualizarCultivoDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Cultivos);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var cultivo = await _cultivos.ObtenerPorIdAsync(id, cancellationToken);

        if (cultivo is null)
        {
            throw new ErrorNoEncontrado("El cultivo no existe.");
        }

        if (cultivo.Version != dto.Version)
        {
            throw new ErrorDeConflicto(
                "El cultivo fue modificado por otro usuario. Recargá los datos.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _cultivos.ExisteNombreAsync(
                cultivo.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otro cultivo con ese nombre en la empresa.");
        }

        cultivo.Nombre = nombre;
        cultivo.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(cultivo);
    }

    /// <summary>Desactiva un cultivo (baja lógica).</summary>
    public async Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Cultivos);

        var cultivo = await _cultivos.ObtenerPorIdAsync(id, cancellationToken);

        if (cultivo is null)
        {
            throw new ErrorNoEncontrado("El cultivo no existe.");
        }

        if (!cultivo.Activo)
        {
            return;
        }

        cultivo.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}
