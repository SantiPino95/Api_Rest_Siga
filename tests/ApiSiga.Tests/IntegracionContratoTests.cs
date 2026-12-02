using System.Net;
using System.Net.Http.Json;
using ApiSiga.Contracts;
using ApiSiga.Contracts.Auth;
using ApiSiga.Contracts.Campanas;
using ApiSiga.Contracts.Cultivos;
using ApiSiga.Contracts.Empresas;
using ApiSiga.Contracts.Establecimientos;
using ApiSiga.Contracts.Potreros;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Contracts.Usuarios;
using ApiSiga.Infrastructure.Persistencia;

namespace ApiSiga.Tests;

/// <summary>
/// Pruebas del contrato HTTP: campos de auditoría, filtros del administrador
/// general, reemplazo de potreros y cierre idempotente.
/// </summary>
public sealed class IntegracionContratoTests : IClassFixture<SigaApiFactory>
{
    private readonly SigaApiFactory _fabrica;

    public IntegracionContratoTests(SigaApiFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task EntidadesCreadas_TienenFechaCreacion()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var empresas = await cliente.GetFromJsonAsync<List<EmpresaDto>>(
            "/api/v1/empresas", SigaApiFactory.OpcionesJson);

        Assert.NotNull(empresas);
        Assert.NotEmpty(empresas!);
        Assert.All(empresas!, empresa => Assert.NotEqual(default, empresa.FechaCreacion));

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/empresas",
            new CrearEmpresaDto { Nombre = $"Empresa fecha {Guid.NewGuid():N}" },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var creada = await respuesta.Content.ReadFromJsonAsync<EmpresaDto>(
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(creada);
        Assert.NotEqual(default, creada!.FechaCreacion);
    }

    [Fact]
    public async Task ActualizarEmpresa_SinRazonSocial_NoPisaElValor()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var empresas = await cliente.GetFromJsonAsync<List<EmpresaDto>>(
            "/api/v1/empresas", SigaApiFactory.OpcionesJson);
        var original = empresas!.Single(e => e.Id == IdsSemilla.EmpresaAgroSur);

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/v1/empresas/{original.Id}",
            new ActualizarEmpresaDto
            {
                Id = original.Id,
                Nombre = original.Nombre,
                RazonSocial = null,
                Activo = original.Activo,
                Version = original.Version
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var actualizada = await respuesta.Content.ReadFromJsonAsync<EmpresaDto>(
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(actualizada);
        Assert.Equal(original.RazonSocial, actualizada!.RazonSocial);
    }

    [Fact]
    public async Task AdminGeneral_FiltraCultivosPorEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var cultivos = await cliente.GetFromJsonAsync<List<CultivoDto>>(
            $"/api/v1/cultivos?empresaId={IdsSemilla.EmpresaCampoNorte}",
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(cultivos);
        Assert.NotEmpty(cultivos!);
        Assert.All(cultivos!, cultivo =>
            Assert.Equal(IdsSemilla.EmpresaCampoNorte, cultivo.EmpresaId));
    }

    [Fact]
    public async Task AdminGeneral_FiltraCampanasPorEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var campanas = await cliente.GetFromJsonAsync<List<CampanaDto>>(
            $"/api/v1/campanas?empresaId={IdsSemilla.EmpresaCampoNorte}",
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(campanas);
        Assert.NotEmpty(campanas!);
        Assert.All(campanas!, campana =>
            Assert.Equal(IdsSemilla.EmpresaCampoNorte, campana.EmpresaId));
    }

    [Fact]
    public async Task AdminGeneral_FiltraUsuariosPorEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var usuarios = await cliente.GetFromJsonAsync<List<UsuarioDto>>(
            $"/api/v1/usuarios?empresaId={IdsSemilla.EmpresaCampoNorte}",
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(usuarios);
        Assert.NotEmpty(usuarios!);
        Assert.All(usuarios!, usuario =>
            Assert.Equal(IdsSemilla.EmpresaCampoNorte, usuario.EmpresaId));
    }

    [Fact]
    public async Task AdminGeneral_FiltraPotrerosPorEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var potreros = await cliente.GetFromJsonAsync<List<PotreroDto>>(
            $"/api/v1/potreros?empresaId={IdsSemilla.EmpresaCampoNorte}",
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(potreros);
        Assert.NotEmpty(potreros!);
        Assert.All(potreros!, potrero =>
            Assert.Equal(IdsSemilla.EmpresaCampoNorte, potrero.EmpresaId));
    }

    [Fact]
    public async Task AdminGeneral_FiltraEstablecimientosPorEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var establecimientos = await cliente.GetFromJsonAsync<List<EstablecimientoDto>>(
            $"/api/v1/establecimientos?empresaId={IdsSemilla.EmpresaCampoNorte}",
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(establecimientos);
        Assert.NotEmpty(establecimientos!);
        Assert.All(establecimientos!, establecimiento =>
            Assert.Equal(IdsSemilla.EmpresaCampoNorte, establecimiento.EmpresaId));
    }

    [Fact]
    public async Task UsuarioDeEmpresa_IgnoraElFiltroDeOtraEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var cultivos = await cliente.GetFromJsonAsync<List<CultivoDto>>(
            $"/api/v1/cultivos?empresaId={IdsSemilla.EmpresaCampoNorte}",
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(cultivos);
        Assert.NotEmpty(cultivos!);
        Assert.All(cultivos!, cultivo =>
            Assert.Equal(IdsSemilla.EmpresaAgroSur, cultivo.EmpresaId));
    }

    [Fact]
    public async Task ActualizarCampana_ReemplazaPotrerosYReutilizaBajaLogica()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var inicio = new DateTime(2032, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2032, 6, 30, 0, 0, 0, DateTimeKind.Utc);

        var creada = await CrearCampanaAsync(
            cliente, inicio, fin, [IdsSemilla.PotreroNorte]);

        Assert.Single(creada.Potreros);
        Assert.Equal(IdsSemilla.PotreroNorte, creada.Potreros[0].PotreroId);

        var actualizada = await ActualizarCampanaAsync(
            cliente,
            creada,
            inicio,
            fin,
            [IdsSemilla.PotreroSur]);

        Assert.Single(actualizada.Potreros);
        Assert.Equal(IdsSemilla.PotreroSur, actualizada.Potreros[0].PotreroId);

        // Se vuelve a agregar un potrero que había quedado anulado: debe reutilizar
        // la asignación existente y no chocar con el índice único.
        var conAmbos = await ActualizarCampanaAsync(
            cliente,
            actualizada,
            inicio,
            fin,
            [IdsSemilla.PotreroNorte, IdsSemilla.PotreroSur]);

        Assert.Equal(2, conAmbos.Potreros.Count);
        Assert.Contains(conAmbos.Potreros, p => p.PotreroId == IdsSemilla.PotreroNorte);
        Assert.Contains(conAmbos.Potreros, p => p.PotreroId == IdsSemilla.PotreroSur);

        // null conserva la selección actual.
        var sinCambios = await ActualizarCampanaAsync(
            cliente,
            conAmbos,
            inicio,
            fin,
            null);

        Assert.Equal(2, sinCambios.Potreros.Count);
    }

    [Fact]
    public async Task CerrarPotrero_ValidaVersionYEsIdempotente()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var inicio = new DateTime(2033, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var fin = new DateTime(2033, 6, 30, 0, 0, 0, DateTimeKind.Utc);
        var fechaCierre = new DateTime(2033, 4, 15, 0, 0, 0, DateTimeKind.Utc);

        var campana = await CrearCampanaAsync(
            cliente, inicio, fin, [IdsSemilla.PotreroNorte, IdsSemilla.PotreroSur]);

        var norte = campana.Potreros.Single(p => p.PotreroId == IdsSemilla.PotreroNorte);

        var versionIncorrecta = await cliente.PutAsJsonAsync(
            $"/api/v1/campanas/{campana.Id}/potreros/{norte.Id}/cerrar",
            new CerrarCampanaPotreroDto
            {
                FechaFin = fechaCierre,
                Version = norte.Version + 99
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Conflict, versionIncorrecta.StatusCode);

        var cierre = await cliente.PutAsJsonAsync(
            $"/api/v1/campanas/{campana.Id}/potreros/{norte.Id}/cerrar",
            new CerrarCampanaPotreroDto
            {
                FechaFin = fechaCierre,
                Version = norte.Version
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.OK, cierre.StatusCode);

        var cerrado = await cierre.Content.ReadFromJsonAsync<CampanaPotreroDto>(
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(cerrado);
        Assert.Equal(EstadoCampana.Cerrada, cerrado!.Estado);
        Assert.Equal(fechaCierre, cerrado.FechaFin);

        var repetido = await cliente.PutAsJsonAsync(
            $"/api/v1/campanas/{campana.Id}/potreros/{norte.Id}/cerrar",
            new CerrarCampanaPotreroDto { FechaFin = fechaCierre },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.OK, repetido.StatusCode);
    }

    [Fact]
    public async Task AuthYo_DevuelveElPerfilDeLaSesion()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var yo = await cliente.GetFromJsonAsync<UsuarioSesionDto>(
            "/api/v1/auth/yo", SigaApiFactory.OpcionesJson);

        Assert.NotNull(yo);
        Assert.Equal("empresa@siga.demo", yo!.Email);
        Assert.Equal(RolUsuario.AdministradorEmpresa, yo.Rol);
        Assert.Equal(IdsSemilla.EmpresaAgroSur, yo.EmpresaId);
    }

    [Fact]
    public async Task AdminEmpresa_NoPuedeEditarSuPropioUsuario()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var yo = await cliente.GetFromJsonAsync<UsuarioSesionDto>(
            "/api/v1/auth/yo", SigaApiFactory.OpcionesJson);

        var usuarios = await cliente.GetFromJsonAsync<List<UsuarioDto>>(
            "/api/v1/usuarios", SigaApiFactory.OpcionesJson);

        var propio = usuarios!.Single(u => u.Id == yo!.Id);

        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/v1/usuarios/{propio.Id}",
            new ActualizarUsuarioDto
            {
                Id = propio.Id,
                Nombre = propio.Nombre,
                Rol = propio.Rol,
                Activo = propio.Activo,
                EmpresaId = propio.EmpresaId,
                EstablecimientoIds = propio.Establecimientos.Select(e => e.Id).ToList(),
                Version = propio.Version
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task DeleteEmpresa_DevuelveNoContentYDesactiva()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var nombre = $"Empresa baja {Guid.NewGuid():N}";

        var creadaRespuesta = await cliente.PostAsJsonAsync(
            "/api/v1/empresas",
            new CrearEmpresaDto { Nombre = nombre },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, creadaRespuesta.StatusCode);
        var creada = await creadaRespuesta.Content.ReadFromJsonAsync<EmpresaDto>(
            SigaApiFactory.OpcionesJson);

        var baja = await cliente.DeleteAsync($"/api/v1/empresas/{creada!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);

        var despues = await cliente.GetFromJsonAsync<EmpresaDto>(
            $"/api/v1/empresas/{creada.Id}", SigaApiFactory.OpcionesJson);

        Assert.NotNull(despues);
        Assert.False(despues!.Activo);
    }

    private static async Task<CampanaDto> CrearCampanaAsync(
        HttpClient cliente,
        DateTime inicio,
        DateTime fin,
        List<Guid> potreroIds)
    {
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/campanas",
            new CrearCampanaDto
            {
                Nombre = $"Campaña contrato {Guid.NewGuid():N}",
                CultivoId = IdsSemilla.CultivoSoja,
                FechaInicio = inicio,
                FechaFin = fin,
                PotreroIds = potreroIds
            },
            SigaApiFactory.OpcionesJson);

        if (respuesta.StatusCode != HttpStatusCode.Created)
        {
            Assert.Fail(
                $"Se esperaba 201 al crear la campaña y se recibió {(int)respuesta.StatusCode}: "
                + await respuesta.Content.ReadAsStringAsync());
        }

        var campana = await respuesta.Content.ReadFromJsonAsync<CampanaDto>(
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(campana);
        return campana!;
    }

    private static async Task<CampanaDto> ActualizarCampanaAsync(
        HttpClient cliente,
        CampanaDto campana,
        DateTime inicio,
        DateTime fin,
        List<Guid>? potreroIds)
    {
        var respuesta = await cliente.PutAsJsonAsync(
            $"/api/v1/campanas/{campana.Id}",
            new ActualizarCampanaDto
            {
                Id = campana.Id,
                Nombre = campana.Nombre,
                CultivoId = campana.CultivoId,
                FechaInicio = inicio,
                FechaFin = fin,
                Estado = EstadoCampana.Planificada,
                PotreroIds = potreroIds,
                Version = campana.Version
            },
            SigaApiFactory.OpcionesJson);

        if (respuesta.StatusCode != HttpStatusCode.OK)
        {
            Assert.Fail(
                $"Se esperaba 200 al actualizar la campaña y se recibió {(int)respuesta.StatusCode}: "
                + await respuesta.Content.ReadAsStringAsync());
        }

        var actualizada = await respuesta.Content.ReadFromJsonAsync<CampanaDto>(
            SigaApiFactory.OpcionesJson);

        Assert.NotNull(actualizada);
        return actualizada!;
    }
}
