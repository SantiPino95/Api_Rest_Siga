using System.Net;
using System.Net.Http.Json;
using ApiSiga.Contracts.Auth;
using ApiSiga.Contracts.Empresas;
using ApiSiga.Contracts.Establecimientos;
using ApiSiga.Contracts.Potreros;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Infrastructure.Persistencia;

namespace ApiSiga.Tests;

/// <summary>
/// Pruebas de autenticación y del aislamiento por empresa: cada usuario solo
/// debe ver los datos que le corresponden.
/// </summary>
public sealed class AutenticacionYAislamientoTests : IClassFixture<SigaApiFactory>
{
    private readonly SigaApiFactory _fabrica;

    public AutenticacionYAislamientoTests(SigaApiFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Login_ConCredencialesValidas_DevuelveTokenYPerfil()
    {
        var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new IniciarSesionDto { Email = "empresa@siga.demo", Contrasena = SemillaDatos.ContrasenaDemo },
            SigaApiFactory.OpcionesJson);

        respuesta.EnsureSuccessStatusCode();
        var sesion = await respuesta.Content.ReadFromJsonAsync<RespuestaInicioSesionDto>(SigaApiFactory.OpcionesJson);

        Assert.NotNull(sesion);
        Assert.False(string.IsNullOrWhiteSpace(sesion!.Token));
        Assert.Equal("empresa@siga.demo", sesion.Usuario.Email);
        Assert.Equal(RolUsuario.AdministradorEmpresa, sesion.Usuario.Rol);
        Assert.Equal(IdsSemilla.EmpresaAgroSur, sesion.Usuario.EmpresaId);
        Assert.True(sesion.Expira > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_ConContrasenaIncorrecta_Devuelve401()
    {
        var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new IniciarSesionDto { Email = "empresa@siga.demo", Contrasena = "incorrecta" },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task RutaProtegida_SinToken_Devuelve401()
    {
        var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.GetAsync("/api/v1/empresas");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task AdministradorGeneral_VeTodasLasEmpresas()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var empresas = await cliente.GetFromJsonAsync<List<EmpresaDto>>("/api/v1/empresas", SigaApiFactory.OpcionesJson);

        Assert.NotNull(empresas);
        Assert.Equal(2, empresas!.Count);
        Assert.Contains(empresas, e => e.Id == IdsSemilla.EmpresaAgroSur);
        Assert.Contains(empresas, e => e.Id == IdsSemilla.EmpresaCampoNorte);
    }

    [Fact]
    public async Task UsuarioDeEmpresa_SoloVeSuEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var empresas = await cliente.GetFromJsonAsync<List<EmpresaDto>>("/api/v1/empresas", SigaApiFactory.OpcionesJson);

        Assert.NotNull(empresas);
        var empresa = Assert.Single(empresas!);
        Assert.Equal(IdsSemilla.EmpresaAgroSur, empresa.Id);
    }

    [Fact]
    public async Task UsuarioDeOtraEmpresa_NoVeEstablecimientosAjenos()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa2@siga.demo");

        var establecimientos = await cliente.GetFromJsonAsync<List<EstablecimientoDto>>(
            "/api/v1/establecimientos", SigaApiFactory.OpcionesJson);

        Assert.NotNull(establecimientos);
        Assert.NotEmpty(establecimientos!);
        Assert.All(establecimientos!, e => Assert.Equal(IdsSemilla.EmpresaCampoNorte, e.EmpresaId));
        Assert.DoesNotContain(establecimientos!, e => e.Id == IdsSemilla.EstablecimientoLaEsperanza);
    }

    [Fact]
    public async Task UsuarioDeEmpresa_NoPuedeLeerOtraEmpresaPorId()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.GetAsync($"/api/v1/empresas/{IdsSemilla.EmpresaCampoNorte}");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Operario_NoPuedeVerEmpresas()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");

        var respuesta = await cliente.GetAsync("/api/v1/empresas");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Operario_PuedeVerPotrerosDeSuEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");

        var potreros = await cliente.GetFromJsonAsync<List<PotreroDto>>("/api/v1/potreros", SigaApiFactory.OpcionesJson);

        Assert.NotNull(potreros);
        Assert.NotEmpty(potreros!);
        Assert.All(potreros!, p => Assert.Equal(IdsSemilla.EmpresaAgroSur, p.EmpresaId));
    }

    [Fact]
    public async Task Contratista_NoPuedeGestionarEstablecimientos()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("contratista@siga.demo");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/establecimientos",
            new CrearEstablecimientoDto { Nombre = "No permitido" },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }
}
