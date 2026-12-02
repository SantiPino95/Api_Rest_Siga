using ApiSiga.Contracts.Potreros;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de potreros. Un potrero pertenece a un establecimiento y
/// su nombre es único dentro de ese establecimiento. Se permite moverlo de
/// establecimiento, recalculando su empresa.
/// </summary>
public sealed class ServicioPotreros : IServicioPotreros
{
    private readonly IRepositorioPotreros _potreros;
    private readonly IRepositorioEstablecimientos _establecimientos;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioPotreros(
        IRepositorioPotreros potreros,
        IRepositorioEstablecimientos establecimientos,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _potreros = potreros;
        _establecimientos = establecimientos;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista potreros filtrando por empresa y establecimiento.</summary>
    public async Task<IReadOnlyList<PotreroDto>> ListarAsync(
        Guid? empresaId = null,
        Guid? establecimientoId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Potreros);

        var filtroEmpresa = _usuario.ResolverEmpresaFiltro(empresaId);
        var potreros = await _potreros.ListarAsync(
            filtroEmpresa, establecimientoId, incluirInactivos, cancellationToken);

        return potreros.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un potrero (con su establecimiento) o lanza 404.</summary>
    public async Task<PotreroDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Potreros);

        var potrero = await _potreros.ObtenerPorIdAsync(
            id, incluirEstablecimiento: true, cancellationToken);

        return potrero is null
            ? throw new ErrorNoEncontrado("El potrero no existe.")
            : Mapeos.ADto(potrero);
    }

    /// <summary>Crea un potrero validando establecimiento activo y nombre único.</summary>
    public async Task<PotreroDto> CrearAsync(
        CrearPotreroDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Potreros);

        var establecimiento = await _establecimientos.ObtenerPorIdAsync(
            dto.EstablecimientoId, incluirEmpresa: false, cancellationToken);

        if (establecimiento is null)
        {
            throw new ErrorNoEncontrado("El establecimiento no existe.");
        }

        if (!establecimiento.Activo)
        {
            throw new ErrorDeConflicto("No se pueden crear potreros en un establecimiento inactivo.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _potreros.ExisteNombreAsync(
                establecimiento.Id, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un potrero con ese nombre en el establecimiento.");
        }

        var potrero = new Potrero
        {
            EmpresaId = establecimiento.EmpresaId,
            EstablecimientoId = establecimiento.Id,
            Nombre = nombre,
            SuperficieHa = dto.SuperficieHa,
            Limites = dto.Limites?.Trim(),
            Activo = true,
            Establecimiento = establecimiento
        };

        _potreros.Agregar(potrero);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(potrero);
    }

    /// <summary>Actualiza un potrero; permite cambiarlo de establecimiento.</summary>
    public async Task<PotreroDto> ActualizarAsync(
        Guid id,
        ActualizarPotreroDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Potreros);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var potrero = await _potreros.ObtenerPorIdAsync(
            id, incluirEstablecimiento: true, cancellationToken);

        if (potrero is null)
        {
            throw new ErrorNoEncontrado("El potrero no existe.");
        }

        if (potrero.Version != dto.Version)
        {
            throw new ErrorDeConflicto(
                "El potrero fue modificado por otro usuario. Recargá los datos.");
        }

        Establecimiento? establecimiento = potrero.Establecimiento;

        // Si cambia de establecimiento, se valida el destino.
        if (potrero.EstablecimientoId != dto.EstablecimientoId)
        {
            establecimiento = await _establecimientos.ObtenerPorIdAsync(
                dto.EstablecimientoId, incluirEmpresa: false, cancellationToken);

            if (establecimiento is null)
            {
                throw new ErrorNoEncontrado("El establecimiento destino no existe.");
            }

            if (!establecimiento.Activo)
            {
                throw new ErrorDeConflicto(
                    "No se puede mover un potrero a un establecimiento inactivo.");
            }
        }

        // No se puede activar un potrero cuyo establecimiento está inactivo.
        if (dto.Activo && !establecimiento.Activo)
        {
            throw new ErrorDeConflicto(
                "No se puede activar un potrero de un establecimiento inactivo.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _potreros.ExisteNombreAsync(
                dto.EstablecimientoId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto(
                "Ya existe otro potrero con ese nombre en el establecimiento.");
        }

        potrero.EmpresaId = establecimiento.EmpresaId;
        potrero.EstablecimientoId = establecimiento.Id;
        potrero.Nombre = nombre;
        potrero.SuperficieHa = dto.SuperficieHa;
        potrero.Limites = dto.Limites?.Trim();
        potrero.Activo = dto.Activo;
        potrero.Establecimiento = establecimiento;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        return Mapeos.ADto(potrero);
    }

    /// <summary>Desactiva un potrero (baja lógica).</summary>
    public async Task DesactivarAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Potreros);

        var potrero = await _potreros.ObtenerPorIdAsync(
            id, incluirEstablecimiento: false, cancellationToken);

        if (potrero is null)
        {
            throw new ErrorNoEncontrado("El potrero no existe.");
        }

        if (!potrero.Activo)
        {
            return;
        }

        potrero.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }
}
