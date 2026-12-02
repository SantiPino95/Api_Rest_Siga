using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApiSiga.Contracts.Auth;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Contracts.Usuarios;
using ApiSiga.Infrastructure.Persistencia;

namespace ApiSiga.Tests;

/// <summary>
/// Pruebas de usuarios: creación por rol/empresa, alcances, permisos y cambios
/// de contraseña.
/// </summary>
public sealed class UsuariosTests : IClassFixture<SigaApiFactory>
{
    private readonly SigaApiFactory _fabrica;

    public UsuariosTests(SigaApiFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task AdminGeneral_CreaUsuarioEnOtraEmpresa_YLaEmpresaSeRefleja()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var email = EmailNuevo("operario");

        var respuesta = await admin.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Operario Nuevo",
                Email = email,
                Contrasena = "clave-segura-1",
                Rol = RolUsuario.OperarioCampo,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                EstablecimientoIds = [IdsSemilla.EstablecimientoElOmbu]
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var creado = await respuesta.Content.ReadFromJsonAsync<UsuarioDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(creado);
        Assert.Equal(IdsSemilla.EmpresaCampoNorte, creado!.EmpresaId);
        Assert.Equal("Campo Norte", creado.EmpresaNombre);
        Assert.Equal(RolUsuario.OperarioCampo, creado.Rol);
        Assert.Contains(creado.Establecimientos, e => e.Id == IdsSemilla.EstablecimientoElOmbu);

        var cliente = await LoginAsync(email, "clave-segura-1");
        var sesion = await cliente.GetFromJsonAsync<UsuarioSesionDto>(
            "/api/v1/auth/yo", SigaApiFactory.OpcionesJson);

        Assert.NotNull(sesion);
        Assert.Equal(IdsSemilla.EmpresaCampoNorte, sesion!.EmpresaId);
        Assert.Equal("Campo Norte", sesion.EmpresaNombre);
        Assert.Contains(IdsSemilla.EstablecimientoElOmbu, sesion.EstablecimientoIds);
    }

    [Fact]
    public async Task AdminGeneral_PuedeCrearOtroAdministradorGeneral_SinEmpresa()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var email = EmailNuevo("admin-general");

        var respuesta = await admin.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Administrador General Dos",
                Email = email,
                Contrasena = "clave-segura-2",
                Rol = RolUsuario.AdministradorGeneral,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var creado = await respuesta.Content.ReadFromJsonAsync<UsuarioDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(creado);
        Assert.Null(creado!.EmpresaId);
        Assert.Null(creado.EmpresaNombre);
    }

    [Fact]
    public async Task AdminEmpresa_SoloListaUsuariosDeSuEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var usuarios = await cliente.GetFromJsonAsync<List<UsuarioDto>>(
            "/api/v1/usuarios?incluirInactivos=true", SigaApiFactory.OpcionesJson);

        Assert.NotNull(usuarios);
        Assert.NotEmpty(usuarios!);
        Assert.All(usuarios!, u => Assert.Equal(IdsSemilla.EmpresaAgroSur, u.EmpresaId));
        Assert.DoesNotContain(usuarios!, u => u.Rol == RolUsuario.AdministradorGeneral);
    }

    [Fact]
    public async Task AdminEmpresa_NoPuedeCrearUsuarioEnOtraEmpresa()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");
        var email = EmailNuevo("forzado");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Usuario Forzado",
                Email = email,
                Contrasena = "clave-segura-3",
                Rol = RolUsuario.IngenieroAgronomo,
                EmpresaId = IdsSemilla.EmpresaCampoNorte
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var creado = await respuesta.Content.ReadFromJsonAsync<UsuarioDto>(SigaApiFactory.OpcionesJson);
        Assert.NotNull(creado);
        Assert.Equal(IdsSemilla.EmpresaAgroSur, creado!.EmpresaId);
    }

    [Fact]
    public async Task AdminEmpresa_NoPuedeAsignarRolesDirectivos()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Intento Admin",
                Email = EmailNuevo("intento-admin"),
                Contrasena = "clave-segura-4",
                Rol = RolUsuario.AdministradorEmpresa
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task CrearUsuario_ConCorreoDuplicado_Devuelve409()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var respuesta = await admin.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Duplicado",
                Email = "admin@siga.demo",
                Contrasena = "clave-segura-5",
                Rol = RolUsuario.IngenieroAgronomo,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task CrearUsuario_ConEstablecimientoDeOtraEmpresa_Devuelve400()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var respuesta = await admin.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Establecimiento Ajeno",
                Email = EmailNuevo("establecimiento-ajeno"),
                Contrasena = "clave-segura-6",
                Rol = RolUsuario.IngenieroAgronomo,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                EstablecimientoIds = [IdsSemilla.EstablecimientoElOmbu]
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task CrearUsuario_OperarioSinEstablecimiento_Devuelve400()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");

        var respuesta = await admin.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Operario Sin Campo",
                Email = EmailNuevo("operario-sin-campo"),
                Contrasena = "clave-segura-7",
                Rol = RolUsuario.OperarioCampo,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task UsuarioDesactivado_NoPuedeIniciarSesion()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var email = EmailNuevo("desactivado");
        var creado = await CrearUsuarioAsync(admin, email, RolUsuario.IngenieroAgronomo);

        var baja = await admin.DeleteAsync($"/api/v1/usuarios/{creado.Id}");
        Assert.Equal(HttpStatusCode.NoContent, baja.StatusCode);

        var login = await _fabrica.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/login",
            new IniciarSesionDto { Email = email, Contrasena = "clave-segura-8" },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Operario_NoPuedeVerUsuarios()
    {
        var cliente = await _fabrica.ClienteAutenticadoAsync("operario@siga.demo");

        var respuesta = await cliente.GetAsync("/api/v1/usuarios");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task AdminEmpresa_NoPuedeEditarAOtroAdministrador()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var creado = await CrearUsuarioAsync(
            admin, EmailNuevo("admin-empresa"), RolUsuario.AdministradorEmpresa);

        var empresa = await _fabrica.ClienteAutenticadoAsync("empresa@siga.demo");

        var respuesta = await empresa.PutAsJsonAsync(
            $"/api/v1/usuarios/{creado.Id}",
            new ActualizarUsuarioDto
            {
                Id = creado.Id,
                Nombre = "Nombre Cambiado",
                Rol = RolUsuario.AdministradorEmpresa,
                Activo = true,
                Version = creado.Version
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task ActualizarUsuario_ConVersionVieja_Devuelve409()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var creado = await CrearUsuarioAsync(admin, EmailNuevo("version"), RolUsuario.IngenieroAgronomo);

        var respuesta = await admin.PutAsJsonAsync(
            $"/api/v1/usuarios/{creado.Id}",
            new ActualizarUsuarioDto
            {
                Id = creado.Id,
                Nombre = "Nombre Actualizado",
                Rol = RolUsuario.IngenieroAgronomo,
                Activo = true,
                Version = creado.Version + 99
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task CambiarContrasena_PermiteIngresarConLaNueva()
    {
        var admin = await _fabrica.ClienteAutenticadoAsync("admin@siga.demo");
        var email = EmailNuevo("contrasena");
        var creado = await CrearUsuarioAsync(admin, email, RolUsuario.IngenieroAgronomo);

        var cambio = await admin.PutAsJsonAsync(
            $"/api/v1/usuarios/{creado.Id}/contrasena",
            new CambiarContrasenaDto { Contrasena = "nueva-clave-9" },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);

        var conNueva = await LoginAsync(email, "nueva-clave-9");
        Assert.NotNull(conNueva);

        var conVieja = await _fabrica.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/login",
            new IniciarSesionDto { Email = email, Contrasena = "clave-segura-8" },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Unauthorized, conVieja.StatusCode);
    }

    private static string EmailNuevo(string prefijo) =>
        $"{prefijo}.{Guid.NewGuid():N}@siga.test";

    private static async Task<UsuarioDto> CrearUsuarioAsync(
        HttpClient cliente,
        string email,
        RolUsuario rol)
    {
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Usuario de prueba",
                Email = email,
                Contrasena = "clave-segura-8",
                Rol = rol,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            },
            SigaApiFactory.OpcionesJson);

        respuesta.EnsureSuccessStatusCode();

        var creado = await respuesta.Content.ReadFromJsonAsync<UsuarioDto>(SigaApiFactory.OpcionesJson);
        return creado!;
    }

    private async Task<HttpClient> LoginAsync(string email, string contrasena)
    {
        var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new IniciarSesionDto { Email = email, Contrasena = contrasena },
            SigaApiFactory.OpcionesJson);

        respuesta.EnsureSuccessStatusCode();

        var sesion = await respuesta.Content.ReadFromJsonAsync<RespuestaInicioSesionDto>(
            SigaApiFactory.OpcionesJson);

        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sesion!.Token);

        return cliente;
    }
}
