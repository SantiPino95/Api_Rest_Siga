using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ApiSiga.Contracts;
using ApiSiga.Contracts.Campanas;
using ApiSiga.Contracts.Cultivos;
using ApiSiga.Contracts.Sincronizacion;
using ApiSiga.Infrastructure.Persistencia;

namespace ApiSiga.Tests;

/// <summary>
/// Pruebas del endpoint de sincronización offline: idempotencia por clave,
/// revalidación de permisos, solapamientos y versiones.
/// </summary>
public sealed class SincronizacionTests : IClassFixture<SigaApiFactory>
{
    private readonly SigaApiFactory _fabrica;

    public SincronizacionTests(SigaApiFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Sincronizacion_ReintentarMismaClave_DevuelveDuplicada()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var clave = $"cultivo-{Guid.NewGuid():N}";
        var nombre = $"Cultivo sync {Guid.NewGuid():N}";

        var solicitud = new SolicitudSincronizacionDto
        {
            Operaciones =
            [
                new OperacionSincronizacionDto(
                    clave,
                    "cultivo",
                    AccionSincronizacion.Crear,
                    Guid.NewGuid(),
                    null,
                    JsonSerializer.SerializeToElement(
                        new CrearCultivoDto { Nombre = nombre },
                        SigaApiFactory.OpcionesJson))
            ]
        };

        var primera = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);
        primera.EnsureSuccessStatusCode();

        var resultadosPrimera = await primera.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);

        var aceptada = Assert.Single(resultadosPrimera!);
        Assert.Equal(ResultadoSincronizacion.Aceptada, aceptada.Resultado);
        Assert.NotNull(aceptada.IdServidor);

        var segunda = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);
        segunda.EnsureSuccessStatusCode();

        var resultadosSegunda = await segunda.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);

        var duplicada = Assert.Single(resultadosSegunda!);
        Assert.Equal(ResultadoSincronizacion.Duplicada, duplicada.Resultado);

        var cultivos = await cliente.GetFromJsonAsync<List<CultivoDto>>(
            "/api/v1/cultivos?incluirInactivos=true", SigaApiFactory.OpcionesJson);

        Assert.Single(cultivos!, c => c.Nombre == nombre);
    }

    [Fact]
    public async Task Sincronizacion_RevalidaPermisosDelToken()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");

        var solicitud = new SolicitudSincronizacionDto
        {
            Operaciones =
            [
                new OperacionSincronizacionDto(
                    $"cultivo-{Guid.NewGuid():N}",
                    "cultivo",
                    AccionSincronizacion.Crear,
                    Guid.NewGuid(),
                    null,
                    JsonSerializer.SerializeToElement(
                        new CrearCultivoDto { Nombre = $"No permitido {Guid.NewGuid():N}" },
                        SigaApiFactory.OpcionesJson))
            ]
        };

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);

        respuesta.EnsureSuccessStatusCode();

        var resultados = await respuesta.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);

        var resultado = Assert.Single(resultados!);
        Assert.Equal(ResultadoSincronizacion.Error, resultado.Resultado);
        Assert.NotNull(resultado.Detalle);
    }

    [Fact]
    public async Task Sincronizacion_RevalidaSolapamientoDeCampanas()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var solicitud = new SolicitudSincronizacionDto
        {
            Operaciones =
            [
                new OperacionSincronizacionDto(
                    $"campana-{Guid.NewGuid():N}",
                    "campana",
                    AccionSincronizacion.Crear,
                    Guid.NewGuid(),
                    null,
                    JsonSerializer.SerializeToElement(
                        new CrearCampanaDto
                        {
                            Nombre = $"Soja sync {Guid.NewGuid():N}",
                            CultivoId = IdsSemilla.CultivoSoja,
                            FechaInicio = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
                            FechaFin = new DateTime(2027, 1, 31, 0, 0, 0, DateTimeKind.Utc),
                            PotreroIds = [IdsSemilla.PotreroNorte]
                        },
                        SigaApiFactory.OpcionesJson))
            ]
        };

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);

        respuesta.EnsureSuccessStatusCode();

        var resultados = await respuesta.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);

        var resultado = Assert.Single(resultados!);
        Assert.Equal(ResultadoSincronizacion.Conflicto, resultado.Resultado);
    }

    [Fact]
    public async Task Sincronizacion_VersionDesactualizada_DevuelveConflicto()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var nombre = $"Cultivo version {Guid.NewGuid():N}";

        var creado = await cliente.PostAsJsonAsync(
            "/api/v1/cultivos",
            new CrearCultivoDto { Nombre = nombre },
            SigaApiFactory.OpcionesJson);
        creado.EnsureSuccessStatusCode();

        var cultivo = await creado.Content
            .ReadFromJsonAsync<CultivoDto>(SigaApiFactory.OpcionesJson);

        Assert.NotNull(cultivo);

        var solicitud = new SolicitudSincronizacionDto
        {
            Operaciones =
            [
                new OperacionSincronizacionDto(
                    $"cultivo-{Guid.NewGuid():N}",
                    "cultivo",
                    AccionSincronizacion.Actualizar,
                    cultivo!.Id,
                    cultivo.Version + 5,
                    JsonSerializer.SerializeToElement(
                        new ActualizarCultivoDto { Nombre = $"{nombre} editado" },
                        SigaApiFactory.OpcionesJson))
            ]
        };

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);

        respuesta.EnsureSuccessStatusCode();

        var resultados = await respuesta.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);

        var resultado = Assert.Single(resultados!);
        Assert.Equal(ResultadoSincronizacion.Conflicto, resultado.Resultado);

        var cultivos = await cliente.GetFromJsonAsync<List<CultivoDto>>(
            "/api/v1/cultivos?incluirInactivos=true", SigaApiFactory.OpcionesJson);

        Assert.Single(cultivos!, c => c.Nombre == nombre);
    }

    [Fact]
    public async Task Sincronizacion_SinClaveIdempotencia_DevuelveError()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var solicitud = new SolicitudSincronizacionDto
        {
            Operaciones =
            [
                new OperacionSincronizacionDto(
                    "  ",
                    "cultivo",
                    AccionSincronizacion.Crear,
                    Guid.NewGuid(),
                    null,
                    JsonSerializer.SerializeToElement(
                        new CrearCultivoDto { Nombre = $"Sin clave {Guid.NewGuid():N}" },
                        SigaApiFactory.OpcionesJson))
            ]
        };

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/sincronizacion", solicitud, SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var resultados = await respuesta.Content
            .ReadFromJsonAsync<List<ResultadoSincronizacionDto>>(SigaApiFactory.OpcionesJson);

        var resultado = Assert.Single(resultados!);
        Assert.Equal(ResultadoSincronizacion.Error, resultado.Resultado);
    }
}
