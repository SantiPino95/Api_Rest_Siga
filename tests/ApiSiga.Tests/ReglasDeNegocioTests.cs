using System.Net;
using System.Net.Http.Json;
using ApiSiga.Contracts;
using ApiSiga.Contracts.Campanas;
using ApiSiga.Contracts.Empresas;
using ApiSiga.Contracts.Establecimientos;
using ApiSiga.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ApiSiga.Tests;

/// <summary>
/// Pruebas de reglas de negocio: empresa tomada del token, nombres duplicados,
/// concurrencia por versión, solapamiento de campañas y auditoría.
/// </summary>
public sealed class ReglasDeNegocioTests : IClassFixture<SigaApiFactory>
{
    private readonly SigaApiFactory _fabrica;

    public ReglasDeNegocioTests(SigaApiFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task CrearEstablecimiento_TomaLaEmpresaDelToken()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/establecimientos",
            new CrearEstablecimientoDto
            {
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                Nombre = "Establecimiento de prueba",
                SuperficieHa = 42
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var creado = await respuesta.Content.ReadFromJsonAsync<EstablecimientoDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(creado);
        Assert.Equal(IdsSemilla.EmpresaAgroSur, creado!.EmpresaId);
    }

    [Fact]
    public async Task CrearEstablecimiento_ConNombreDuplicado_Devuelve409()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/establecimientos",
            new CrearEstablecimientoDto { Nombre = "La Esperanza" },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task ActualizarEstablecimiento_ConVersionVieja_Devuelve409()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var establecimientos = await cliente.GetFromJsonAsync<List<EstablecimientoDto>>(
            "/api/v1/establecimientos", SigaApiFactory.OpcionesJson);
        var original = establecimientos!.First(e => e.Nombre == "La Esperanza");

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/v1/establecimientos/{original.Id}",
            new ActualizarEstablecimientoDto
            {
                Id = original.Id,
                Nombre = original.Nombre,
                Ubicacion = original.Ubicacion,
                Responsables = original.Responsables,
                SuperficieHa = original.SuperficieHa,
                Activo = original.Activo,
                Version = original.Version + 99
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task CrearCampana_Solapada_Devuelve409()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/campanas",
            new CrearCampanaDto
            {
                Nombre = "Soja superpuesta",
                CultivoId = IdsSemilla.CultivoSoja,
                FechaInicio = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2027, 1, 31, 0, 0, 0, DateTimeKind.Utc),
                PotreroIds = [IdsSemilla.PotreroNorte]
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task CrearCampana_ConPotreroDeOtraEmpresa_Devuelve404()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/campanas",
            new CrearCampanaDto
            {
                Nombre = "Campaña ajena",
                CultivoId = IdsSemilla.CultivoSoja,
                FechaInicio = new DateTime(2028, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2028, 6, 30, 0, 0, 0, DateTimeKind.Utc),
                PotreroIds = [IdsSemilla.PotreroEste]
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task DesactivarEmpresa_ComoAdministradorDeEmpresa_Devuelve403()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.DeleteAsync($"/api/v1/empresas/{IdsSemilla.EmpresaAgroSur}");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task GuardarCambios_RegistraAuditoria()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/cultivos",
            new ApiSiga.Contracts.Cultivos.CrearCultivoDto { Nombre = "Cultivo auditado" },
            SigaApiFactory.OpcionesJson);

        respuesta.EnsureSuccessStatusCode();

        using var alcance = _fabrica.CrearAlcance();
        var db = alcance.ServiceProvider.GetRequiredService<SigaDbContext>();

        var auditoria = await db.Auditorias
            .Where(a => a.Entidad == "Cultivo" && a.Accion == AccionAuditoria.Alta)
            .OrderByDescending(a => a.FechaHoraUtc)
            .FirstOrDefaultAsync();

        Assert.NotNull(auditoria);
        Assert.Equal(IdsSemilla.EmpresaAgroSur, auditoria!.EmpresaId);
        Assert.NotNull(auditoria.UsuarioId);
    }

    [Fact]
    public async Task CultivoInactivo_NoSePuedeUsarEnCampanaNueva()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var creado = await cliente.PostAsJsonAsync(
            "/api/v1/cultivos",
            new ApiSiga.Contracts.Cultivos.CrearCultivoDto { Nombre = "Cultivo a desactivar" },
            SigaApiFactory.OpcionesJson);
        var cultivo = await creado.Content.ReadFromJsonAsync<ApiSiga.Contracts.Cultivos.CultivoDto>(
            SigaApiFactory.OpcionesJson);

        await cliente.DeleteAsync($"/api/v1/cultivos/{cultivo!.Id}");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/campanas",
            new CrearCampanaDto
            {
                Nombre = "Campaña con cultivo inactivo",
                CultivoId = cultivo.Id,
                FechaInicio = new DateTime(2029, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2029, 6, 30, 0, 0, 0, DateTimeKind.Utc),
                PotreroIds = [IdsSemilla.PotreroNorte]
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }
}
