using ApiSiga.Contracts.Contratistas;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Conversiones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;
using ApiSiga.Core.Servicios.Comun;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Lógica de negocio de contratistas. Un contratista puede existir sin cuenta
/// de acceso, o quedar vinculado a un usuario con rol Contratista.
/// </summary>
public sealed class ServicioContratistas : IServicioContratistas
{
    private readonly IRepositorioContratistas _contratistas;
    private readonly IRepositorioUsuarios _usuarios;
    private readonly IRepositorioEmpresas _empresas;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioContratistas(
        IRepositorioContratistas contratistas,
        IRepositorioUsuarios usuarios,
        IRepositorioEmpresas empresas,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _contratistas = contratistas;
        _usuarios = usuarios;
        _empresas = empresas;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Lista los contratistas visibles para el usuario.</summary>
    public async Task<IReadOnlyList<ContratistaDto>> ListarAsync(
        Guid? empresaId = null,
        bool incluirInactivos = false,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Contratistas);

        var filtro = _usuario.ResolverEmpresaFiltro(empresaId);
        var contratistas = await _contratistas.ListarAsync(filtro, incluirInactivos, cancellationToken);

        return contratistas.Select(Mapeos.ADto).ToList();
    }

    /// <summary>Obtiene un contratista o lanza 404.</summary>
    public async Task<ContratistaDto> ObtenerAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirAcceso(ModuloSiga.Contratistas);

        var contratista = await _contratistas.ObtenerPorIdAsync(id, cancellationToken);

        return contratista is null
            ? throw new ErrorNoEncontrado("El contratista no existe.")
            : Mapeos.ADto(contratista);
    }

    /// <summary>Crea un contratista; valida nombre único y el usuario vinculado.</summary>
    public async Task<ContratistaDto> CrearAsync(
        CrearContratistaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Contratistas);

        var empresaId = _usuario.ResolverEmpresa(dto.EmpresaId);
        await ReglasDeUsuarios.ExigirEmpresaActivaAsync(_empresas, empresaId, cancellationToken);

        var nombre = dto.Nombre.Trim();
        if (await _contratistas.ExisteNombreAsync(empresaId, nombre, null, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe un contratista con ese nombre en la empresa.");
        }

        // Si se vincula una cuenta, debe ser un usuario Contratista de la misma empresa.
        await ValidarUsuarioAsync(dto.UsuarioId, empresaId, null, cancellationToken);

        var contratista = new Contratista
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            UsuarioId = dto.UsuarioId,
            Activo = true
        };

        _contratistas.Agregar(contratista);
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        // Se vuelve a leer para incluir los datos del usuario vinculado en el DTO.
        var creado = await _contratistas.ObtenerPorIdAsync(contratista.Id, cancellationToken);
        return Mapeos.ADto(creado!);
    }

    /// <summary>Actualiza un contratista validando versión, nombre y usuario vinculado.</summary>
    public async Task<ContratistaDto> ActualizarAsync(
        Guid id,
        ActualizarContratistaDto dto,
        CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Contratistas);

        if (id != dto.Id)
        {
            throw new ErrorDeValidacion("El identificador de la ruta no coincide con el cuerpo.");
        }

        var contratista = await _contratistas.ObtenerPorIdAsync(id, cancellationToken);
        if (contratista is null)
        {
            throw new ErrorNoEncontrado("El contratista no existe.");
        }

        if (contratista.Version != dto.Version)
        {
            throw new ErrorDeConflicto("El contratista fue modificado por otro usuario. Recargá los datos.");
        }

        var nombre = dto.Nombre.Trim();
        if (await _contratistas.ExisteNombreAsync(
                contratista.EmpresaId, nombre, id, cancellationToken))
        {
            throw new ErrorDeConflicto("Ya existe otro contratista con ese nombre en la empresa.");
        }

        await ValidarUsuarioAsync(dto.UsuarioId, contratista.EmpresaId, id, cancellationToken);

        contratista.Nombre = nombre;
        contratista.UsuarioId = dto.UsuarioId;
        contratista.Activo = dto.Activo;

        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);

        var actualizado = await _contratistas.ObtenerPorIdAsync(contratista.Id, cancellationToken);
        return Mapeos.ADto(actualizado!);
    }

    /// <summary>Desactiva un contratista (baja lógica).</summary>
    public async Task DesactivarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _usuario.ExigirGestion(ModuloSiga.Contratistas);

        var contratista = await _contratistas.ObtenerPorIdAsync(id, cancellationToken);
        if (contratista is null)
        {
            throw new ErrorNoEncontrado("El contratista no existe.");
        }

        if (!contratista.Activo)
        {
            return;
        }

        contratista.Activo = false;
        await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Valida que el usuario a vincular exista, esté activo, sea Contratista, sea
    /// de la misma empresa y no esté ya vinculado a otro contratista.
    /// </summary>
    private async Task ValidarUsuarioAsync(
        Guid? usuarioId,
        Guid empresaId,
        Guid? excluirContratistaId,
        CancellationToken cancellationToken)
    {
        if (usuarioId is not { } idUsuario)
        {
            return;
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(idUsuario, conDetalle: false, cancellationToken);

        if (usuario is null
            || !usuario.Activo
            || usuario.EmpresaId != empresaId
            || usuario.Rol is not RolUsuario.Contratista)
        {
            throw new ErrorDeValidacion(
                "El usuario vinculado debe existir, estar activo, tener rol Contratista y pertenecer a la misma empresa.");
        }

        var existente = await _contratistas.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        if (existente is not null && existente.Id != excluirContratistaId)
        {
            throw new ErrorDeConflicto("Ese usuario ya está vinculado a otro contratista.");
        }
    }
}
