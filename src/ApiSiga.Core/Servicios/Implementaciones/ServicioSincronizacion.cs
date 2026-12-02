using System.Text.Json;
using System.Text.Json.Serialization;
using ApiSiga.Contracts;
using ApiSiga.Contracts.Campanas;
using ApiSiga.Contracts.Cultivos;
using ApiSiga.Contracts.Empresas;
using ApiSiga.Contracts.Establecimientos;
using ApiSiga.Contracts.Eventos;
using ApiSiga.Contracts.Potreros;
using ApiSiga.Contracts.Sincronizacion;
using ApiSiga.Contracts.Usuarios;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using ApiSiga.Core.Excepciones;
using ApiSiga.Core.Repositorios;

namespace ApiSiga.Core.Servicios.Implementaciones;

/// <summary>
/// Replica en el servidor las operaciones que un cliente offline acumuló.
/// Cada operación se revalida con el usuario del token: el dispositivo nunca
/// decide permisos, solapamientos ni versiones.
/// </summary>
public sealed class ServicioSincronizacion : IServicioSincronizacion
{
    /// <summary>Opciones de JSON que respetan nombres en camelCase y enums como texto.</summary>
    private static readonly JsonSerializerOptions OpcionesJson = CrearOpciones();

    private readonly IServicioEmpresas _empresas;
    private readonly IServicioEstablecimientos _establecimientos;
    private readonly IServicioPotreros _potreros;
    private readonly IServicioCultivos _cultivos;
    private readonly IServicioCampanas _campanas;
    private readonly IServicioUsuarios _usuarios;
    private readonly IServicioEventos _eventos;
    private readonly IRepositorioOperacionesSincronizacion _operaciones;
    private readonly IUnidadDeTrabajo _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public ServicioSincronizacion(
        IServicioEmpresas empresas,
        IServicioEstablecimientos establecimientos,
        IServicioPotreros potreros,
        IServicioCultivos cultivos,
        IServicioCampanas campanas,
        IServicioUsuarios usuarios,
        IServicioEventos eventos,
        IRepositorioOperacionesSincronizacion operaciones,
        IUnidadDeTrabajo unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _empresas = empresas;
        _establecimientos = establecimientos;
        _potreros = potreros;
        _cultivos = cultivos;
        _campanas = campanas;
        _usuarios = usuarios;
        _eventos = eventos;
        _operaciones = operaciones;
        _unidadDeTrabajo = unidadDeTrabajo;
        _usuario = usuario;
    }

    /// <summary>Procesa cada operación del lote en orden y devuelve su resultado.</summary>
    public async Task<IReadOnlyList<ResultadoSincronizacionDto>> ProcesarAsync(
        IReadOnlyList<OperacionSincronizacionDto> operaciones,
        CancellationToken cancellationToken = default)
    {
        var resultados = new List<ResultadoSincronizacionDto>(operaciones.Count);

        foreach (var operacion in operaciones)
        {
            resultados.Add(await ProcesarUnaAsync(operacion, cancellationToken));
        }

        return resultados;
    }

    /// <summary>
    /// Procesa una sola operación: valida la clave, detecta duplicados, ejecuta
    /// el servicio correspondiente y registra el resultado.
    /// </summary>
    private async Task<ResultadoSincronizacionDto> ProcesarUnaAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        var clave = operacion.ClaveIdempotencia?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(clave))
        {
            return new ResultadoSincronizacionDto(
                clave,
                operacion.Entidad,
                operacion.EntidadId,
                ResultadoSincronizacion.Error,
                "La clave de idempotencia es obligatoria.",
                null,
                null);
        }

        // Si la clave ya se procesó, la operación se considera duplicada.
        var existente = await _operaciones.ObtenerPorClaveAsync(clave, cancellationToken);

        if (existente is not null)
        {
            return new ResultadoSincronizacionDto(
                clave,
                existente.Entidad,
                existente.EntidadId,
                ResultadoSincronizacion.Duplicada,
                existente.Detalle ?? "La operación ya fue procesada.",
                existente.EntidadId,
                null);
        }

        ResultadoSincronizacionDto resultado;

        try
        {
            var (idServidor, versionServidor) = await EjecutarAsync(operacion, cancellationToken);

            resultado = new ResultadoSincronizacionDto(
                clave,
                operacion.Entidad,
                operacion.EntidadId,
                ResultadoSincronizacion.Aceptada,
                null,
                idServidor,
                versionServidor);
        }
        catch (ErrorDeAplicacion error)
        {
            // Una operación fallida no debe contaminar las siguientes: se descarta.
            _unidadDeTrabajo.DescartarCambios();

            resultado = new ResultadoSincronizacionDto(
                clave,
                operacion.Entidad,
                operacion.EntidadId,
                error is ErrorDeConflicto
                    ? ResultadoSincronizacion.Conflicto
                    : ResultadoSincronizacion.Error,
                error.Message,
                null,
                null);
        }
        catch (Exception)
        {
            _unidadDeTrabajo.DescartarCambios();

            resultado = new ResultadoSincronizacionDto(
                clave,
                operacion.Entidad,
                operacion.EntidadId,
                ResultadoSincronizacion.Error,
                "No se pudo procesar la operación en el servidor.",
                null,
                null);
        }

        return await RegistrarAsync(operacion, resultado, cancellationToken);
    }

    /// <summary>Elige el servicio a invocar según el nombre de la entidad.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        var entidad = operacion.Entidad.Trim().ToLowerInvariant();

        return entidad switch
        {
            "empresa" => await EjecutarEmpresaAsync(operacion, cancellationToken),
            "establecimiento" => await EjecutarEstablecimientoAsync(operacion, cancellationToken),
            "potrero" => await EjecutarPotreroAsync(operacion, cancellationToken),
            "cultivo" => await EjecutarCultivoAsync(operacion, cancellationToken),
            "campana" or "campaña" => await EjecutarCampanaAsync(operacion, cancellationToken),
            "usuario" => await EjecutarUsuarioAsync(operacion, cancellationToken),
            "evento" => await EjecutarEventoAsync(operacion, cancellationToken),
            _ => throw new ErrorDeValidacion(
                $"La entidad '{operacion.Entidad}' no está soportada para sincronización.")
        };
    }

    /// <summary>Ejecuta una operación de sincronización sobre empresas.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarEmpresaAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        switch (operacion.Accion)
        {
            case AccionSincronizacion.Crear:
                var creada = await _empresas.CrearAsync(
                    Deserializar<CrearEmpresaDto>(operacion.Datos), cancellationToken);
                return (creada.Id, creada.Version);

            case AccionSincronizacion.Actualizar:
                var actualizar = Deserializar<ActualizarEmpresaDto>(operacion.Datos);
                actualizar.Id = operacion.EntidadId;
                if (operacion.Version is { } version)
                {
                    actualizar.Version = version;
                }

                var actualizada = await _empresas.ActualizarAsync(
                    operacion.EntidadId, actualizar, cancellationToken);
                return (actualizada.Id, actualizada.Version);

            case AccionSincronizacion.Eliminar:
                await _empresas.DesactivarAsync(operacion.EntidadId, cancellationToken);
                return (operacion.EntidadId, null);

            default:
                throw new ErrorDeValidacion("La acción de sincronización no es válida.");
        }
    }

    /// <summary>Ejecuta una operación de sincronización sobre establecimientos.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarEstablecimientoAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        switch (operacion.Accion)
        {
            case AccionSincronizacion.Crear:
                var creado = await _establecimientos.CrearAsync(
                    Deserializar<CrearEstablecimientoDto>(operacion.Datos), cancellationToken);
                return (creado.Id, creado.Version);

            case AccionSincronizacion.Actualizar:
                var actualizar = Deserializar<ActualizarEstablecimientoDto>(operacion.Datos);
                actualizar.Id = operacion.EntidadId;
                if (operacion.Version is { } version)
                {
                    actualizar.Version = version;
                }

                var actualizado = await _establecimientos.ActualizarAsync(
                    operacion.EntidadId, actualizar, cancellationToken);
                return (actualizado.Id, actualizado.Version);

            case AccionSincronizacion.Eliminar:
                await _establecimientos.DesactivarAsync(operacion.EntidadId, cancellationToken);
                return (operacion.EntidadId, null);

            default:
                throw new ErrorDeValidacion("La acción de sincronización no es válida.");
        }
    }

    /// <summary>Ejecuta una operación de sincronización sobre potreros.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarPotreroAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        switch (operacion.Accion)
        {
            case AccionSincronizacion.Crear:
                var creado = await _potreros.CrearAsync(
                    Deserializar<CrearPotreroDto>(operacion.Datos), cancellationToken);
                return (creado.Id, creado.Version);

            case AccionSincronizacion.Actualizar:
                var actualizar = Deserializar<ActualizarPotreroDto>(operacion.Datos);
                actualizar.Id = operacion.EntidadId;
                if (operacion.Version is { } version)
                {
                    actualizar.Version = version;
                }

                var actualizado = await _potreros.ActualizarAsync(
                    operacion.EntidadId, actualizar, cancellationToken);
                return (actualizado.Id, actualizado.Version);

            case AccionSincronizacion.Eliminar:
                await _potreros.DesactivarAsync(operacion.EntidadId, cancellationToken);
                return (operacion.EntidadId, null);

            default:
                throw new ErrorDeValidacion("La acción de sincronización no es válida.");
        }
    }

    /// <summary>Ejecuta una operación de sincronización sobre cultivos.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarCultivoAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        switch (operacion.Accion)
        {
            case AccionSincronizacion.Crear:
                var creado = await _cultivos.CrearAsync(
                    Deserializar<CrearCultivoDto>(operacion.Datos), cancellationToken);
                return (creado.Id, creado.Version);

            case AccionSincronizacion.Actualizar:
                var actualizar = Deserializar<ActualizarCultivoDto>(operacion.Datos);
                actualizar.Id = operacion.EntidadId;
                if (operacion.Version is { } version)
                {
                    actualizar.Version = version;
                }

                var actualizado = await _cultivos.ActualizarAsync(
                    operacion.EntidadId, actualizar, cancellationToken);
                return (actualizado.Id, actualizado.Version);

            case AccionSincronizacion.Eliminar:
                await _cultivos.DesactivarAsync(operacion.EntidadId, cancellationToken);
                return (operacion.EntidadId, null);

            default:
                throw new ErrorDeValidacion("La acción de sincronización no es válida.");
        }
    }

    /// <summary>Ejecuta una operación de sincronización sobre campañas.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarCampanaAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        switch (operacion.Accion)
        {
            case AccionSincronizacion.Crear:
                var creada = await _campanas.CrearAsync(
                    Deserializar<CrearCampanaDto>(operacion.Datos), cancellationToken);
                return (creada.Id, creada.Version);

            case AccionSincronizacion.Actualizar:
                var actualizar = Deserializar<ActualizarCampanaDto>(operacion.Datos);
                actualizar.Id = operacion.EntidadId;
                if (operacion.Version is { } version)
                {
                    actualizar.Version = version;
                }

                var actualizada = await _campanas.ActualizarAsync(
                    operacion.EntidadId, actualizar, cancellationToken);
                return (actualizada.Id, actualizada.Version);

            case AccionSincronizacion.Eliminar:
                await _campanas.AnularAsync(operacion.EntidadId, cancellationToken);
                return (operacion.EntidadId, null);

            default:
                throw new ErrorDeValidacion("La acción de sincronización no es válida.");
        }
    }

    /// <summary>Ejecuta una operación de sincronización sobre usuarios.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarUsuarioAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        switch (operacion.Accion)
        {
            case AccionSincronizacion.Crear:
                var creado = await _usuarios.CrearAsync(
                    Deserializar<CrearUsuarioDto>(operacion.Datos), cancellationToken);
                return (creado.Id, creado.Version);

            case AccionSincronizacion.Actualizar:
                var actualizar = Deserializar<ActualizarUsuarioDto>(operacion.Datos);
                actualizar.Id = operacion.EntidadId;
                if (operacion.Version is { } version)
                {
                    actualizar.Version = version;
                }

                var actualizado = await _usuarios.ActualizarAsync(
                    operacion.EntidadId, actualizar, cancellationToken);
                return (actualizado.Id, actualizado.Version);

            case AccionSincronizacion.Eliminar:
                await _usuarios.DesactivarAsync(operacion.EntidadId, cancellationToken);
                return (operacion.EntidadId, null);

            default:
                throw new ErrorDeValidacion("La acción de sincronización no es válida.");
        }
    }

    /// <summary>Ejecuta una operación de sincronización sobre eventos.</summary>
    private async Task<(Guid? IdServidor, long? VersionServidor)> EjecutarEventoAsync(
        OperacionSincronizacionDto operacion,
        CancellationToken cancellationToken)
    {
        switch (operacion.Accion)
        {
            case AccionSincronizacion.Crear:
                var crear = Deserializar<CrearEventoDto>(operacion.Datos);

                // Se usa el id del cliente si no vino en los datos, para idempotencia.
                if (crear.Id is null)
                {
                    crear.Id = operacion.EntidadId;
                }

                var creado = await _eventos.CrearAsync(crear, cancellationToken);
                return (creado.Id, creado.Version);

            case AccionSincronizacion.Actualizar:
                var actualizar = Deserializar<ActualizarEventoDto>(operacion.Datos);
                actualizar.Id = operacion.EntidadId;
                if (operacion.Version is { } version)
                {
                    actualizar.Version = version;
                }

                var actualizado = await _eventos.ActualizarAsync(
                    operacion.EntidadId, actualizar, cancellationToken);
                return (actualizado.Id, actualizado.Version);

            case AccionSincronizacion.Eliminar:
                await _eventos.AnularAsync(
                    operacion.EntidadId, "Anulado por sincronización.", cancellationToken);
                return (operacion.EntidadId, null);

            default:
                throw new ErrorDeValidacion("La acción de sincronización no es válida.");
        }
    }

    /// <summary>
    /// Persiste el resultado de la operación. Si otro dispositivo registró la misma
    /// clave al mismo tiempo, el índice único falla y se responde como duplicada.
    /// </summary>
    private async Task<ResultadoSincronizacionDto> RegistrarAsync(
        OperacionSincronizacionDto operacion,
        ResultadoSincronizacionDto resultado,
        CancellationToken cancellationToken)
    {
        var clave = operacion.ClaveIdempotencia.Trim();

        _operaciones.Agregar(new OperacionSincronizacion
        {
            EmpresaId = _usuario.EmpresaId,
            UsuarioId = _usuario.UsuarioId,
            Entidad = operacion.Entidad,
            EntidadId = resultado.IdServidor ?? operacion.EntidadId,
            ClaveIdempotencia = clave,
            Resultado = resultado.Resultado,
            FechaHoraUtc = DateTime.UtcNow,
            Detalle = resultado.Detalle
        });

        try
        {
            await _unidadDeTrabajo.GuardarCambiosAsync(cancellationToken);
            return resultado;
        }
        catch (ErrorDeConflicto)
        {
            _unidadDeTrabajo.DescartarCambios();

            var registrada = await _operaciones.ObtenerPorClaveAsync(clave, cancellationToken);

            if (registrada is null)
            {
                throw;
            }

            return new ResultadoSincronizacionDto(
                clave,
                registrada.Entidad,
                registrada.EntidadId,
                ResultadoSincronizacion.Duplicada,
                registrada.Detalle ?? "La operación ya fue procesada.",
                registrada.EntidadId,
                null);
        }
    }

    /// <summary>Deserializa los datos de la operación al DTO que espera cada servicio.</summary>
    private static T Deserializar<T>(JsonElement datos)
    {
        if (datos.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            throw new ErrorDeValidacion("La operación no incluye datos.");
        }

        try
        {
            return JsonSerializer.Deserialize<T>(datos.GetRawText(), OpcionesJson)
                   ?? throw new ErrorDeValidacion("Los datos de la operación no son válidos.");
        }
        catch (JsonException error)
        {
            throw new ErrorDeValidacion(
                $"Los datos de la operación no son válidos: {error.Message}");
        }
    }

    /// <summary>Crea las opciones de JSON usadas para leer las operaciones.</summary>
    private static JsonSerializerOptions CrearOpciones()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opciones.Converters.Add(new JsonStringEnumConverter());
        return opciones;
    }
}
