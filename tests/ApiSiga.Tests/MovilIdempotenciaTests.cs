using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ApiSiga.Contracts;
using ApiSiga.Contracts.Eventos;
using ApiSiga.Contracts.Sincronizacion;
using ApiSiga.Core.Entidades;
using ApiSiga.Infrastructure.Persistencia;
using Microsoft.Extensions.DependencyInjection;

namespace ApiSiga.Tests;

/// <summary>
/// Contratos usados por la app móvil offline: GUID de cliente e idempotencia.
/// </summary>
public sealed class MovilIdempotenciaTests : IClassFixture<SigaApiFactory>
{
    private readonly SigaApiFactory _fabrica;

    public MovilIdempotenciaTests(SigaApiFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Evento_ConGuidDelCliente_NoSeDuplicaAlReintentar()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");
        var idCliente = Guid.NewGuid();

        var dto = new CrearEventoDto
        {
            Id = idCliente,
            CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
            TipoEventoId = IdsSemilla.TipoEventoAplicacion,
            Fecha = DateTime.UtcNow.AddMinutes(-5),
            Descripcion = "Informe móvil con GUID local"
        };

        var primera = await cliente.PostAsJsonAsync(
            "/api/v1/eventos", dto, SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);

        var eventoPrimero = await primera.Content.ReadFromJsonAsync<EventoDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(eventoPrimero);
        Assert.Equal(idCliente, eventoPrimero!.Id);

        // Simula una respuesta perdida: mismo GUID, misma operación.
        var reintento = await cliente.PostAsJsonAsync(
            "/api/v1/eventos", dto, SigaApiFactory.OpcionesJson);
        Assert.Equal(HttpStatusCode.Created, reintento.StatusCode);

        var eventoReintentado = await reintento.Content.ReadFromJsonAsync<EventoDto>(
            SigaApiFactory.OpcionesJson);
        Assert.Equal(idCliente, eventoReintentado!.Id);

        var eventos = await cliente.GetFromJsonAsync<List<EventoDto>>(
            "/api/v1/eventos", SigaApiFactory.OpcionesJson);
        Assert.Single(eventos!, e => e.Id == idCliente);
    }

    [Fact]
    public async Task Sincronizacion_Evento_UsaGuidDelClienteYEsIdempotente()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");
        var idCliente = Guid.NewGuid();

        var dto = new CrearEventoDto
        {
            Id = idCliente,
            CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
            TipoEventoId = IdsSemilla.TipoEventoSiembra,
            Fecha = DateTime.UtcNow.AddMinutes(-5)
        };

        var solicitud = new SolicitudSincronizacionDto
        {
            Operaciones =
            [
                new OperacionSincronizacionDto(
                    $"evento-{idCliente:N}",
                    "evento",
                    AccionSincronizacion.Crear,
                    idCliente,
                    null,
                    JsonSerializer.SerializeToElement(dto, SigaApiFactory.OpcionesJson))
            ]
        };

        var primera = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);
        primera.EnsureSuccessStatusCode();

        var resultadosPrimera = await primera.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);
        var aceptada = Assert.Single(resultadosPrimera!);
        Assert.Equal(ResultadoSincronizacion.Aceptada, aceptada.Resultado);
        Assert.Equal(idCliente, aceptada.IdServidor);

        var segunda = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);
        segunda.EnsureSuccessStatusCode();

        var resultadosSegunda = await segunda.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);
        var duplicada = Assert.Single(resultadosSegunda!);
        Assert.Equal(ResultadoSincronizacion.Duplicada, duplicada.Resultado);

        var eventos = await cliente.GetFromJsonAsync<List<EventoDto>>(
            "/api/v1/eventos", SigaApiFactory.OpcionesJson);
        Assert.Single(eventos!, e => e.Id == idCliente);
    }

    [Fact]
    public async Task Fotografia_ConIdDelCliente_NoSeDuplicaAlReintentar()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");

        var respuestaEvento = await cliente.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoAplicacion,
                Fecha = DateTime.UtcNow.AddMinutes(-5)
            },
            SigaApiFactory.OpcionesJson);
        respuestaEvento.EnsureSuccessStatusCode();

        var evento = await respuestaEvento.Content.ReadFromJsonAsync<EventoDto>(
            SigaApiFactory.OpcionesJson);
        Assert.NotNull(evento);

        var idFoto = Guid.NewGuid();

        static MultipartFormDataContent CrearContenido(Guid idFoto)
        {
            var contenido = new MultipartFormDataContent();
            var archivo = new ByteArrayContent([1, 2, 3, 4, 5]);
            archivo.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            contenido.Add(archivo, "archivo", "foto.png");
            contenido.Add(new StringContent(idFoto.ToString()), "id");
            return contenido;
        }

        var primera = await cliente.PostAsync(
            $"/api/v1/eventos/{evento!.Id}/fotografias", CrearContenido(idFoto));
        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);

        var fotoPrimera = await primera.Content.ReadFromJsonAsync<FotografiaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.Equal(idFoto, fotoPrimera!.Id);

        var reintento = await cliente.PostAsync(
            $"/api/v1/eventos/{evento.Id}/fotografias", CrearContenido(idFoto));
        Assert.Equal(HttpStatusCode.Created, reintento.StatusCode);

        var fotoReintentada = await reintento.Content.ReadFromJsonAsync<FotografiaDto>(
            SigaApiFactory.OpcionesJson);
        Assert.Equal(idFoto, fotoReintentada!.Id);

        var conFotos = await cliente.GetFromJsonAsync<EventoDto>(
            $"/api/v1/eventos/{evento.Id}", SigaApiFactory.OpcionesJson);
        Assert.Single(conFotos!.Fotografias, f => f.Id == idFoto);
    }

    [Fact]
    public async Task Evento_ConGuidCliente_DeOtraEmpresa_Devuelve403()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");
        var otraEmpresa = await _fabrica.ClienteAutenticadoAsync("empresa2@siga.demo");
        var idCliente = Guid.NewGuid();

        var creacion = await ingeniero.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                Id = idCliente,
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoSiembra,
                Fecha = DateTime.UtcNow.AddMinutes(-5)
            },
            SigaApiFactory.OpcionesJson);
        creacion.EnsureSuccessStatusCode();

        // El GUID local no debe permitir leer ni reutilizar un evento ajeno.
        var respuesta = await otraEmpresa.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                Id = idCliente,
                CampanaPotreroId = IdsSemilla.CampanaPotreroMaizEste,
                TipoEventoId = IdsSemilla.TipoEventoSiembra,
                Fecha = DateTime.UtcNow.AddMinutes(-5)
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Evento_ConGuidCliente_FueraDelAlcanceDelOperario_Devuelve403()
    {
        var ingeniero = await _fabrica.ClienteAutenticadoAsync("ingeniero@siga.demo");
        var operario = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");
        var idCliente = Guid.NewGuid();
        var establecimientoId = Guid.NewGuid();
        var potreroId = Guid.NewGuid();
        var campanaId = Guid.NewGuid();
        var campanaPotreroId = Guid.NewGuid();

        // Potrero de la misma empresa pero fuera del alcance del operario demo.
        using (var alcance = _fabrica.CrearAlcance())
        {
            var db = alcance.ServiceProvider.GetRequiredService<SigaDbContext>();
            db.Establecimientos.Add(new Establecimiento
            {
                Id = establecimientoId,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Establecimiento fuera de alcance"
            });
            db.Potreros.Add(new Potrero
            {
                Id = potreroId,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                EstablecimientoId = establecimientoId,
                Nombre = "Potrero fuera de alcance"
            });
            db.Campanas.Add(new Campana
            {
                Id = campanaId,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                CultivoId = IdsSemilla.CultivoSoja,
                Nombre = "Campaña fuera de alcance",
                FechaInicio = DateTime.UtcNow.AddDays(-1),
                FechaFin = DateTime.UtcNow.AddDays(30),
                Estado = EstadoCampana.Activa
            });
            db.CampanaPotreros.Add(new CampanaPotrero
            {
                Id = campanaPotreroId,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                CampanaId = campanaId,
                PotreroId = potreroId,
                FechaInicio = DateTime.UtcNow.AddDays(-1),
                FechaFin = DateTime.UtcNow.AddDays(30),
                Estado = EstadoCampana.Activa
            });
            await db.SaveChangesAsync();
        }

        var creacion = await ingeniero.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                Id = idCliente,
                CampanaPotreroId = campanaPotreroId,
                TipoEventoId = IdsSemilla.TipoEventoSiembra,
                Fecha = DateTime.UtcNow.AddMinutes(-5)
            },
            SigaApiFactory.OpcionesJson);
        creacion.EnsureSuccessStatusCode();

        // Intenta "reutilizar" el Id con un potrero dentro de su alcance.
        var respuesta = await operario.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                Id = idCliente,
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoSiembra,
                Fecha = DateTime.UtcNow.AddMinutes(-5)
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Contratista_NoPuedeCrearEventoConGuidDelCliente()
    {
        var contratista = await _fabrica.ClienteAutenticadoAsync("contratista@siga.demo");

        var respuesta = await contratista.PostAsJsonAsync(
            "/api/v1/eventos",
            new CrearEventoDto
            {
                Id = Guid.NewGuid(),
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoSiembra,
                Fecha = DateTime.UtcNow.AddMinutes(-5)
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }
}
