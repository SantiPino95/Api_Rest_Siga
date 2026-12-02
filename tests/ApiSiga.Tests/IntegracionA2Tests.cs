using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApiSiga.Contracts;
using ApiSiga.Contracts.Catalogos;
using ApiSiga.Contracts.Contratistas;
using ApiSiga.Contracts.Eventos;
using ApiSiga.Contracts.Insumos;
using ApiSiga.Contracts.Maquinaria;
using ApiSiga.Contracts.Reportes;
using ApiSiga.Contracts.Tareas;
using ApiSiga.Infrastructure.Persistencia;

namespace ApiSiga.Tests;

/// <summary>
/// Pruebas de integración de los módulos A2: catálogos, eventos, fotografías,
/// tareas, recursos, contratistas, reportes y auditoría.
/// </summary>
public sealed class IntegracionA2Tests : IClassFixture<SigaApiFactory>
{
    private readonly SigaApiFactory _fabrica;

    public IntegracionA2Tests(SigaApiFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task TiposEvento_CrudYVersion()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var existentes = await cliente.GetFromJsonAsync<List<TipoEventoDto>>(
            "/api/v1/tipos-evento", SigaApiFactory.OpcionesJson);
        Assert.NotNull(existentes);
        Assert.Contains(existentes!, t => t.Id == IdsSemilla.TipoEventoAplicacion);

        var creada = await cliente.PostAsJsonAsync(
            "/api/v1/tipos-evento",
            new CrearTipoEventoDto { Nombre = "Incendio rural" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var dto = await creada.Content.ReadFromJsonAsync<TipoEventoDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(dto);

        var duplicado = await cliente.PostAsJsonAsync(
            "/api/v1/tipos-evento",
            new CrearTipoEventoDto { Nombre = "Incendio rural" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);

        var versionVieja = await cliente.PutAsJsonAsync(
            $"/api/v1/tipos-evento/{dto!.Id}",
            new ActualizarTipoEventoDto
            {
                Id = dto.Id,
                Nombre = "Incendio",
                Activo = true,
                Version = dto.Version + 99
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Conflict, versionVieja.StatusCode);

        var actualizada = await cliente.PutAsJsonAsync(
            $"/api/v1/tipos-evento/{dto.Id}",
            new ActualizarTipoEventoDto
            {
                Id = dto.Id,
                Nombre = "Incendio forestal",
                Activo = true,
                Version = dto.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, actualizada.StatusCode);
        var modificado = await actualizada.Content.ReadFromJsonAsync<TipoEventoDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(modificado);
        Assert.Equal("Incendio forestal", modificado!.Nombre);
        Assert.True(modificado.Version > dto.Version);

        var baja = await cliente.DeleteAsync($"/api/v1/tipos-evento/{dto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);

        var conInactivos = await cliente.GetFromJsonAsync<List<TipoEventoDto>>(
            "/api/v1/tipos-evento?incluirInactivos=true", SigaApiFactory.OpcionesJson);
        Assert.NotNull(conInactivos);
        Assert.Contains(conInactivos!, t => t.Id == dto.Id && !t.Activo);
    }

    [Fact]
    public async Task TiposEvento_ObtenerPorId()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var dto = await cliente.GetFromJsonAsync<TipoEventoDto>(
            $"/api/v1/tipos-evento/{IdsSemilla.TipoEventoSiembra}",
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(dto);
        Assert.Equal("Siembra", dto!.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Catalogos_PermisosPorRol()
    {
        var operario = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");
        var lista = await operario.GetFromJsonAsync<List<TipoEventoDto>>(
            "/api/v1/tipos-evento", SigaApiFactory.OpcionesJson);
        Assert.NotNull(lista);

        var altaOperario = await operario.PostAsJsonAsync(
            "/api/v1/tipos-evento",
            new CrearTipoEventoDto { Nombre = "Solo lectura" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Forbidden, altaOperario.StatusCode);

        var contratista = await _fabrica.ClienteAutenticadoAsync("contratista@siga.demo");
        var listaContratista = await contratista.GetAsync("/api/v1/tipos-evento");
        Assert.Equal(HttpStatusCode.Forbidden, listaContratista.StatusCode);
    }

    [Fact]
    public async Task TiposTarea_Crud()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var existentes = await cliente.GetFromJsonAsync<List<TipoTareaDto>>(
            "/api/v1/tipos-tarea", SigaApiFactory.OpcionesJson);
        Assert.NotNull(existentes);
        Assert.Contains(existentes!, t => t.Id == IdsSemilla.TipoTareaPulverizacion);

        var detalle = await cliente.GetFromJsonAsync<TipoTareaDto>(
            $"/api/v1/tipos-tarea/{IdsSemilla.TipoTareaPulverizacion}",
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(detalle);
        Assert.Equal("Pulverización", detalle!.Nombre);

        var creada = await cliente.PostAsJsonAsync(
            "/api/v1/tipos-tarea",
            new CrearTipoTareaDto { Nombre = "Monitoreo de plagas" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var dto = await creada.Content.ReadFromJsonAsync<TipoTareaDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(dto);

        var actualizada = await cliente.PutAsJsonAsync(
            $"/api/v1/tipos-tarea/{dto!.Id}",
            new ActualizarTipoTareaDto
            {
                Id = dto.Id,
                Nombre = "Monitoreo de plagas y malezas",
                Activo = true,
                Version = dto.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, actualizada.StatusCode);

        var baja = await cliente.DeleteAsync($"/api/v1/tipos-tarea/{dto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);
    }

    [Fact]
    public async Task Eventos_CrudYAnulacion()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var existentes = await cliente.GetFromJsonAsync<List<EventoDto>>(
            "/api/v1/eventos", SigaApiFactory.OpcionesJson);
        Assert.NotNull(existentes);
        Assert.Contains(existentes!, e => e.Id == IdsSemilla.EventoSiembraDemo);

        var creada = await cliente.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoAplicacion,
                Fecha = new DateTime(2026, 9, 20, 12, 0, 0, DateTimeKind.Utc),
                Descripcion = "Aplicación de herbicida.",
                Ubicacion = "Potrero Norte",
                Latitud = -34.9011,
                Longitud = -56.1645
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var dto = await creada.Content.ReadFromJsonAsync<EventoDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(dto);
        Assert.Equal(EstadoEvento.Registrado, dto!.Estado);

        var futuro = await cliente.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoAplicacion,
                Fecha = DateTime.UtcNow.AddDays(2)
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.BadRequest, futuro.StatusCode);

        var actualizada = await cliente.PutAsJsonAsync(
            $"/api/v1/eventos/{dto.Id}",
            new ActualizarEventoDto
            {
                Id = dto.Id,
                TipoEventoId = dto.TipoEventoId,
                Fecha = dto.Fecha,
                Descripcion = "Aplicación de herbicida en borde.",
                Ubicacion = dto.Ubicacion,
                Latitud = dto.Latitud,
                Longitud = dto.Longitud,
                Version = dto.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, actualizada.StatusCode);
        var modificado = await actualizada.Content.ReadFromJsonAsync<EventoDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(modificado);
        Assert.Equal("Aplicación de herbicida en borde.", modificado!.Descripcion);

        var anular = await cliente.DeleteAsync(
            $"/api/v1/eventos/{dto.Id}?motivoAnulacion=Se%20repiti%C3%B3%20el%20registro");
        Assert.Equal(HttpStatusCode.NoContent, anular.StatusCode);

        var anulado = await cliente.GetFromJsonAsync<EventoDto>(
            $"/api/v1/eventos/{dto.Id}", SigaApiFactory.OpcionesJson);
        Assert.NotNull(anulado);
        Assert.Equal(EstadoEvento.Anulado, anulado!.Estado);
        Assert.Equal("Se repitió el registro", anulado.MotivoAnulacion);

        var sinAnulados = await cliente.GetFromJsonAsync<List<EventoDto>>(
            "/api/v1/eventos", SigaApiFactory.OpcionesJson);
        Assert.NotNull(sinAnulados);
        Assert.DoesNotContain(sinAnulados!, e => e.Id == dto.Id);

        var conAnulados = await cliente.GetFromJsonAsync<List<EventoDto>>(
            "/api/v1/eventos?incluirAnulados=true", SigaApiFactory.OpcionesJson);
        Assert.NotNull(conAnulados);
        Assert.Contains(conAnulados!, e => e.Id == dto.Id);
    }

    [Fact]
    public async Task Operario_PuedeRegistrarEventoEnSusEstablecimientos()
    {
        var operario = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");

        var respuesta = await operario.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoCosecha,
                Fecha = new DateTime(2026, 10, 5, 9, 0, 0, DateTimeKind.Utc),
                Descripcion = "Control de cosecha."
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
    }

    [Fact]
    public async Task Fotografias_Multipart_OcultarYEliminar()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var eventoRespuesta = await ingeniero.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoAplicacion,
                Fecha = new DateTime(2026, 9, 25, 10, 0, 0, DateTimeKind.Utc)
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, eventoRespuesta.StatusCode);
        var evento = await eventoRespuesta.Content.ReadFromJsonAsync<EventoDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(evento);

        using var contenido = new MultipartFormDataContent();
        var bytes = new byte[] { 1, 2, 3, 4, 5 };
        var archivo = new ByteArrayContent(bytes);
        archivo.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        contenido.Add(archivo, "archivo", "foto.png");

        var subida = await ingeniero.PostAsync(
            $"/api/v1/eventos/{evento!.Id}/fotografias", contenido);
        Assert.Equal(HttpStatusCode.Created, subida.StatusCode);
        var foto = await subida.Content.ReadFromJsonAsync<FotografiaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(foto);
        Assert.False(string.IsNullOrWhiteSpace(foto!.Archivo));
        Assert.True(foto.Visible);

        var conFoto = await ingeniero.GetFromJsonAsync<EventoDto>(
            $"/api/v1/eventos/{evento.Id}", SigaApiFactory.OpcionesJson);
        Assert.NotNull(conFoto);
        Assert.Contains(conFoto!.Fotografias, f => f.Id == foto.Id);

        var descarga = await ingeniero.GetAsync(
            $"/api/v1/eventos/{evento.Id}/fotografias/{foto.Id}/archivo");
        Assert.Equal(HttpStatusCode.OK, descarga.StatusCode);

        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var ocultar = await empresa.PutAsJsonAsync(
            $"/api/v1/eventos/{evento.Id}/fotografias/{foto.Id}/ocultar",
            new OcultarFotografiaDto { Motivo = "Foto duplicada", Version = foto.Version },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, ocultar.StatusCode);
        var oculta = await ocultar.Content.ReadFromJsonAsync<FotografiaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(oculta);
        Assert.False(oculta!.Visible);
        Assert.Equal("Foto duplicada", oculta.MotivoOcultamiento);

        var sinOculta = await ingeniero.GetFromJsonAsync<EventoDto>(
            $"/api/v1/eventos/{evento.Id}", SigaApiFactory.OpcionesJson);
        Assert.NotNull(sinOculta);
        Assert.DoesNotContain(sinOculta!.Fotografias, f => f.Id == foto.Id);

        var eliminar = await ingeniero.DeleteAsync(
            $"/api/v1/eventos/{evento.Id}/fotografias/{foto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, eliminar.StatusCode);
    }

    [Fact]
    public async Task Tareas_FlujoCompletoCalculaCostos()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var creada = await ingeniero.PostAsJsonAsync(
            "/api/v1/tareas",
            new CrearTareaDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                EventoId = IdsSemilla.EventoSiembraDemo,
                TipoTareaId = IdsSemilla.TipoTareaPulverizacion,
                Descripcion = "Pulverizar lote norte.",
                FechaPlanificada = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc)
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var tarea = await creada.Content.ReadFromJsonAsync<TareaDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(tarea);
        Assert.Equal(EstadoTarea.Planificada, tarea!.Estado);

        var operario = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");
        var altaOperario = await operario.PostAsJsonAsync(
            "/api/v1/tareas",
            new CrearTareaDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoTareaId = IdsSemilla.TipoTareaPulverizacion
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Forbidden, altaOperario.StatusCode);

        var asignar = await ingeniero.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea.Id}/asignar",
            new AsignarTareaDto
            {
                AsignadaAUsuarioId = IdsSemilla.UsuarioOperario,
                FechaPlanificada = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc),
                Version = tarea.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, asignar.StatusCode);
        var asignada = await asignar.Content.ReadFromJsonAsync<TareaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(asignada);
        Assert.Equal(EstadoTarea.Asignada, asignada!.Estado);
        Assert.Equal(IdsSemilla.UsuarioOperario, asignada.EjecutorId);
        Assert.Equal("Usuario", asignada.EjecutorTipo);

        var ejecutar = await operario.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea.Id}/realizar",
            new RealizarTareaDto
            {
                Resultado = "Pulverización completa.",
                FechaRealizacion = new DateTime(2026, 10, 5, 9, 0, 0, DateTimeKind.Utc),
                SolucionoProblema = true,
                Recursos =
                [
                    new RecursoUtilizadoDto
                    {
                        Tipo = TipoRecursoTarea.Insumo,
                        RecursoId = IdsSemilla.InsumoGlifosato,
                        Cantidad = 2
                    },
                    new RecursoUtilizadoDto
                    {
                        Tipo = TipoRecursoTarea.Maquinaria,
                        RecursoId = IdsSemilla.MaquinariaPulverizadora,
                        Cantidad = 3
                    }
                ],
                Version = asignada.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, ejecutar.StatusCode);
        var realizada = await ejecutar.Content.ReadFromJsonAsync<TareaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(realizada);
        Assert.Equal(EstadoTarea.Realizada, realizada!.Estado);
        Assert.Equal(152m, realizada.Costo!.Value);
        Assert.Equal(2, realizada.Recursos.Count);
        Assert.Contains(realizada.Recursos,
            r => r.Tipo == TipoRecursoTarea.Insumo && r.CostoTotal == 17m);
        Assert.Contains(realizada.Recursos,
            r => r.Tipo == TipoRecursoTarea.Maquinaria && r.CostoTotal == 135m);

        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var verificar = await empresa.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea.Id}/verificar",
            new VerificarTareaDto
            {
                SolucionoProblema = true,
                Version = realizada.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, verificar.StatusCode);
        var verificada = await verificar.Content.ReadFromJsonAsync<TareaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(verificada);
        Assert.Equal(EstadoTarea.Verificada, verificada!.Estado);
        Assert.True(verificada.SolucionoProblema);
        Assert.False(string.IsNullOrWhiteSpace(verificada.VerificadaPor));
    }

    [Fact]
    public async Task Contratista_SoloVeYEjecutaSusTareas()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var creada = await ingeniero.PostAsJsonAsync(
            "/api/v1/tareas",
            new CrearTareaDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoTareaId = IdsSemilla.TipoTareaFertilizacion,
                FechaPlanificada = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc)
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var tarea = await creada.Content.ReadFromJsonAsync<TareaDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(tarea);

        var asignar = await ingeniero.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea!.Id}/asignar",
            new AsignarTareaDto
            {
                AsignadaAContratistaId = IdsSemilla.ContratistaDemo,
                FechaPlanificada = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc),
                Version = tarea.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, asignar.StatusCode);
        var asignada = await asignar.Content.ReadFromJsonAsync<TareaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(asignada);

        var contratista = await _fabrica.ClienteAutenticadoAsync("contratista@siga.demo");

        var lista = await contratista.GetFromJsonAsync<List<TareaDto>>(
            "/api/v1/tareas", SigaApiFactory.OpcionesJson);
        Assert.NotNull(lista);
        Assert.Contains(lista!, t => t.Id == tarea.Id);
        Assert.All(lista!, t => Assert.Equal(IdsSemilla.ContratistaDemo, t.EjecutorId));

        var ajena = await contratista.GetAsync(
            $"/api/v1/tareas/{IdsSemilla.TareaPulverizacionDemo}");
        Assert.Equal(HttpStatusCode.Forbidden, ajena.StatusCode);

        var ejecutar = await contratista.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea.Id}/realizar",
            new RealizarTareaDto
            {
                Resultado = "Fertilización realizada.",
                FechaRealizacion = new DateTime(2026, 10, 5, 9, 0, 0, DateTimeKind.Utc),
                Recursos = [],
                Version = asignada!.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, ejecutar.StatusCode);
    }

    [Fact]
    public async Task Tareas_AnularAntesDeVerificada()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var creada = await ingeniero.PostAsJsonAsync(
            "/api/v1/tareas",
            new CrearTareaDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoTareaId = IdsSemilla.TipoTareaCosecha
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var tarea = await creada.Content.ReadFromJsonAsync<TareaDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(tarea);

        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var anular = await empresa.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea!.Id}/anular",
            new AnularTareaDto
            {
                MotivoAnulacion = "Cosecha suspendida",
                Version = tarea.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, anular.StatusCode);
        var anulada = await anular.Content.ReadFromJsonAsync<TareaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(anulada);
        Assert.Equal(EstadoTarea.Anulada, anulada!.Estado);
        Assert.Equal("Cosecha suspendida", anulada.MotivoAnulacion);

        var verificarAnulada = await empresa.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea.Id}/verificar",
            new VerificarTareaDto { SolucionoProblema = false, Version = anulada.Version },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Conflict, verificarAnulada.StatusCode);
    }

    [Fact]
    public async Task Tareas_ActualizarYEliminar()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var creada = await ingeniero.PostAsJsonAsync(
            "/api/v1/tareas",
            new CrearTareaDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoTareaId = IdsSemilla.TipoTareaFertilizacion,
                Descripcion = "Monitoreo inicial.",
                FechaPlanificada = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc)
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var tarea = await creada.Content.ReadFromJsonAsync<TareaDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(tarea);

        var actualizada = await ingeniero.PutAsJsonAsync(
            $"/api/v1/tareas/{tarea!.Id}",
            new ActualizarTareaDto
            {
                Id = tarea.Id,
                TipoTareaId = tarea.TipoTareaId,
                Descripcion = "Monitoreo actualizado.",
                FechaPlanificada = new DateTime(2026, 11, 25, 8, 0, 0, DateTimeKind.Utc),
                Version = tarea.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, actualizada.StatusCode);
        var modificado = await actualizada.Content.ReadFromJsonAsync<TareaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(modificado);
        Assert.Equal("Monitoreo actualizado.", modificado!.Descripcion);

        var eliminar = await ingeniero.DeleteAsync(
            $"/api/v1/tareas/{tarea.Id}?motivoAnulacion=Se%20adelant%C3%B3%20la%20fecha");
        Assert.Equal(HttpStatusCode.NoContent, eliminar.StatusCode);

        var anulada = await ingeniero.GetFromJsonAsync<TareaDto>(
            $"/api/v1/tareas/{tarea.Id}", SigaApiFactory.OpcionesJson);
        Assert.NotNull(anulada);
        Assert.Equal(EstadoTarea.Anulada, anulada!.Estado);
        Assert.Equal("Se adelantó la fecha", anulada.MotivoAnulacion);
    }

    [Fact]
    public async Task Insumos_CrudYPermisos()
    {
        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var existentes = await empresa.GetFromJsonAsync<List<InsumoDto>>(
            "/api/v1/insumos", SigaApiFactory.OpcionesJson);
        Assert.NotNull(existentes);
        Assert.Contains(existentes!, i => i.Id == IdsSemilla.InsumoGlifosato);

        var detalle = await empresa.GetFromJsonAsync<InsumoDto>(
            $"/api/v1/insumos/{IdsSemilla.InsumoGlifosato}",
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(detalle);
        Assert.Equal("Glifosato", detalle!.Nombre);

        var creada = await empresa.PostAsJsonAsync(
            "/api/v1/insumos",
            new CrearInsumoDto
            {
                Nombre = "Fertilizante de prueba",
                Unidad = "litro",
                PrecioUnitario = 12.5m
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var dto = await creada.Content.ReadFromJsonAsync<InsumoDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(dto);

        var duplicado = await empresa.PostAsJsonAsync(
            "/api/v1/insumos",
            new CrearInsumoDto { Nombre = "Fertilizante de prueba", Unidad = "litro" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);

        var actualizada = await empresa.PutAsJsonAsync(
            $"/api/v1/insumos/{dto!.Id}",
            new ActualizarInsumoDto
            {
                Id = dto.Id,
                Nombre = "Fertilizante actualizado",
                Unidad = "kg",
                PrecioUnitario = 9.75m,
                Activo = true,
                Version = dto.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, actualizada.StatusCode);

        var baja = await empresa.DeleteAsync($"/api/v1/insumos/{dto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);

        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");
        var listaIngeniero = await ingeniero.GetFromJsonAsync<List<InsumoDto>>(
            "/api/v1/insumos", SigaApiFactory.OpcionesJson);
        Assert.NotNull(listaIngeniero);

        var altaIngeniero = await ingeniero.PostAsJsonAsync(
            "/api/v1/insumos",
            new CrearInsumoDto { Nombre = "No autorizado", Unidad = "kg" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Forbidden, altaIngeniero.StatusCode);

        var contratista = await _fabrica.ClienteAutenticadoAsync("contratista@siga.demo");
        var listaContratista = await contratista.GetAsync("/api/v1/insumos");
        Assert.Equal(HttpStatusCode.Forbidden, listaContratista.StatusCode);
    }

    [Fact]
    public async Task Maquinaria_Crud()
    {
        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var existentes = await empresa.GetFromJsonAsync<List<MaquinariaDto>>(
            "/api/v1/maquinaria", SigaApiFactory.OpcionesJson);
        Assert.NotNull(existentes);
        Assert.Contains(existentes!, m => m.Id == IdsSemilla.MaquinariaPulverizadora);

        var detalle = await empresa.GetFromJsonAsync<MaquinariaDto>(
            $"/api/v1/maquinaria/{IdsSemilla.MaquinariaPulverizadora}",
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(detalle);
        Assert.Equal("PUL-001", detalle!.Identificacion);

        var creada = await empresa.PostAsJsonAsync(
            "/api/v1/maquinaria",
            new CrearMaquinariaDto
            {
                Nombre = "Cosechadora",
                Identificacion = "COS-001",
                CostoHora = 90m
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var dto = await creada.Content.ReadFromJsonAsync<MaquinariaDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(dto);

        var actualizada = await empresa.PutAsJsonAsync(
            $"/api/v1/maquinaria/{dto!.Id}",
            new ActualizarMaquinariaDto
            {
                Id = dto.Id,
                Nombre = "Cosechadora principal",
                Identificacion = "COS-001",
                CostoHora = 95m,
                Activo = true,
                Version = dto.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, actualizada.StatusCode);

        var baja = await empresa.DeleteAsync($"/api/v1/maquinaria/{dto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);
    }

    [Fact]
    public async Task Contratistas_CrudYVinculacion()
    {
        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var existentes = await empresa.GetFromJsonAsync<List<ContratistaDto>>(
            "/api/v1/contratistas", SigaApiFactory.OpcionesJson);
        Assert.NotNull(existentes);
        Assert.Contains(existentes!, c => c.Id == IdsSemilla.ContratistaDemo);

        var detalle = await empresa.GetFromJsonAsync<ContratistaDto>(
            $"/api/v1/contratistas/{IdsSemilla.ContratistaDemo}",
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(detalle);
        Assert.Equal("Contratista Demo", detalle!.Nombre);

        var creada = await empresa.PostAsJsonAsync(
            "/api/v1/contratistas",
            new CrearContratistaDto { Nombre = "Contratista API" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var dto = await creada.Content.ReadFromJsonAsync<ContratistaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(dto);

        var duplicado = await empresa.PostAsJsonAsync(
            "/api/v1/contratistas",
            new CrearContratistaDto { Nombre = "Contratista API" },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);

        var invalido = await empresa.PostAsJsonAsync(
            "/api/v1/contratistas",
            new CrearContratistaDto
            {
                Nombre = "Contratista inválido",
                UsuarioId = IdsSemilla.UsuarioEmpresaNorte
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);

        var seed = existentes!.Single(c => c.Id == IdsSemilla.ContratistaDemo);
        var desvincular = await empresa.PutAsJsonAsync(
            $"/api/v1/contratistas/{seed.Id}",
            new ActualizarContratistaDto
            {
                Id = seed.Id,
                Nombre = seed.Nombre,
                UsuarioId = null,
                Activo = true,
                Version = seed.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, desvincular.StatusCode);

        var vincular = await empresa.PutAsJsonAsync(
            $"/api/v1/contratistas/{dto!.Id}",
            new ActualizarContratistaDto
            {
                Id = dto.Id,
                Nombre = dto.Nombre,
                UsuarioId = IdsSemilla.UsuarioContratista,
                Activo = true,
                Version = dto.Version
            },
            SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.OK, vincular.StatusCode);
        var vinculado = await vincular.Content.ReadFromJsonAsync<ContratistaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(vinculado);
        Assert.Equal(IdsSemilla.UsuarioContratista, vinculado!.UsuarioId);

        var baja = await empresa.DeleteAsync($"/api/v1/contratistas/{dto.Id}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);
    }

    [Fact]
    public async Task Reportes_ActividadCostosYTareas()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var actividad = await ingeniero.GetFromJsonAsync<ActividadReporteDto>(
            "/api/v1/reportes/actividad", SigaApiFactory.OpcionesJson);
        Assert.NotNull(actividad);
        Assert.True(actividad!.Eventos >= 1);
        Assert.True(actividad.Tareas >= 1);

        var costos = await ingeniero.GetFromJsonAsync<CostosReporteDto>(
            $"/api/v1/reportes/costos?campanaId={IdsSemilla.CampanaSoja2026}",
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(costos);
        Assert.Equal(IdsSemilla.CampanaSoja2026, costos!.CampanaId);
        Assert.False(string.IsNullOrWhiteSpace(costos.CampanaNombre));
        Assert.True(costos.CostoInsumos >= 0);
        Assert.True(costos.PorTipoTarea.Count >= 1);

        var tareas = await ingeniero.GetFromJsonAsync<TareasReporteDto>(
            "/api/v1/reportes/tareas?estado=Planificada", SigaApiFactory.OpcionesJson);
        Assert.NotNull(tareas);
        Assert.True(tareas!.Total >= 1);
        Assert.Contains(tareas.PorEstado, c => c.Clave == "Planificada");
    }

    [Fact]
    public async Task Auditoria_ListarFiltrarYPaginar()
    {
        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var listado = await empresa.GetFromJsonAsync<ApiSiga.Contracts.Auditoria.AuditoriaPaginadaDto>(
            "/api/v1/auditoria?entidad=Tarea", SigaApiFactory.OpcionesJson);
        Assert.NotNull(listado);
        Assert.True(listado!.Total > 0);
        Assert.All(listado.Items, item =>
        {
            Assert.Equal(IdsSemilla.EmpresaAgroSur, item.EmpresaId);
            Assert.Contains("Tarea", item.Entidad);
        });

        var paginado = await empresa.GetFromJsonAsync<ApiSiga.Contracts.Auditoria.AuditoriaPaginadaDto>(
            "/api/v1/auditoria?pagina=1&tamanoPagina=1", SigaApiFactory.OpcionesJson);
        Assert.NotNull(paginado);
        Assert.Single(paginado!.Items);
        Assert.Equal(1, paginado.Pagina);
        Assert.Equal(1, paginado.TamanoPagina);

        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var norte = await admin.GetFromJsonAsync<ApiSiga.Contracts.Auditoria.AuditoriaPaginadaDto>(
            $"/api/v1/auditoria?empresaId={IdsSemilla.EmpresaCampoNorte}",
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(norte);
        Assert.True(norte!.Total > 0);
        Assert.All(norte.Items, item => Assert.Equal(IdsSemilla.EmpresaCampoNorte, item.EmpresaId));

        var operario = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");
        var sinPermiso = await operario.GetAsync("/api/v1/auditoria");
        Assert.Equal(HttpStatusCode.Forbidden, sinPermiso.StatusCode);
    }
}
