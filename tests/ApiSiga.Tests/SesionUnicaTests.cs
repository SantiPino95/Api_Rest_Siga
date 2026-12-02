using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApiSiga.Contracts.Auth;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Contracts.Usuarios;
using ApiSiga.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace ApiSiga.Tests;

/// <summary>Fuerza la política de bloqueo, distinta del resto de la suite.</summary>
/// <summary>
/// Versión de la fábrica que fuerza la política de sesión única "Bloquear", para
/// probar que un segundo login se rechaza.
/// </summary>
public sealed class SesionUnicaFactory : SigaApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration(configuracion =>
            configuracion.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SesionUnica:Modo"] = "Bloquear"
            }));
    }
}

/// <summary>
/// Pruebas de la regla de sesión única: bloqueo, login forzado, logout y cierre
/// automático al cambiar contraseña o desactivar un usuario.
/// </summary>
public sealed class SesionUnicaTests : IClassFixture<SesionUnicaFactory>
{
    private const string Contrasena = "clave-segura-1";
    private const string ContrasenaNueva = "nueva-clave-9";
    private const string CorreoDemo = "empresa@siga.demo";

    private readonly SesionUnicaFactory _fabrica;

    public SesionUnicaTests(SesionUnicaFactory fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task SegundoLogin_ConSesionActiva_Devuelve409YNoInvalidaLaPrimera()
    {
        var primero = await IngresarAsync(CorreoDemo, SemillaDatos.ContrasenaDemo);

        try
        {
            var respuesta = await _fabrica.CreateClient().PostAsJsonAsync(
                "/api/v1/auth/login",
                new IniciarSesionDto
                {
                    Email = CorreoDemo,
                    Contrasena = SemillaDatos.ContrasenaDemo
                },
                SigaApiFactory.OpcionesJson);

            Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);

            var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.NotNull(problema);
            Assert.Equal("Sesión activa", problema!.Title);
            Assert.Equal("sesion_activa", problema.Extensions["codigo"]?.ToString());

            var yo = await primero.GetAsync("/api/v1/auth/yo");
            Assert.Equal(HttpStatusCode.OK, yo.StatusCode);
        }
        finally
        {
            await SalirAsync(primero);
        }
    }

    [Fact]
    public async Task LoginForzado_CierraLaSesionAnterior()
    {
        var primero = await IngresarAsync(CorreoDemo, SemillaDatos.ContrasenaDemo);
        HttpClient? segundo = null;

        try
        {
            segundo = await IngresarAsync(
                CorreoDemo, SemillaDatos.ContrasenaDemo, forzar: true);

            Assert.Equal(HttpStatusCode.Unauthorized,
                (await primero.GetAsync("/api/v1/auth/yo")).StatusCode);
            Assert.Equal(HttpStatusCode.OK,
                (await segundo.GetAsync("/api/v1/auth/yo")).StatusCode);
        }
        finally
        {
            await SalirAsync(primero);
            if (segundo is not null)
            {
                await SalirAsync(segundo);
            }
        }
    }

    [Fact]
    public async Task Logout_LiberaLaCuentaParaOtroIngreso()
    {
        var primero = await IngresarAsync(CorreoDemo, SemillaDatos.ContrasenaDemo);
        await SalirAsync(primero);

        var segundo = await IngresarAsync(CorreoDemo, SemillaDatos.ContrasenaDemo);

        try
        {
            Assert.Equal(HttpStatusCode.OK,
                (await segundo.GetAsync("/api/v1/auth/yo")).StatusCode);
        }
        finally
        {
            await SalirAsync(segundo);
        }
    }

    [Fact]
    public async Task CambioDeContrasena_CierraLaSesionDelUsuario()
    {
        var admin = await IngresarAsync("admin@siga.demo", SemillaDatos.ContrasenaDemo);
        var email = $"sesion.{Guid.NewGuid():N}@siga.test";
        var creado = await CrearUsuarioAsync(admin, email);
        var usuario = await IngresarAsync(email, Contrasena);
        HttpClient? conNueva = null;

        try
        {
            var cambio = await admin.PutAsJsonAsync(
                $"/api/v1/usuarios/{creado.Id}/contrasena",
                new CambiarContrasenaDto { Contrasena = ContrasenaNueva },
                SigaApiFactory.OpcionesJson);

            Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await usuario.GetAsync("/api/v1/auth/yo")).StatusCode);

            conNueva = await IngresarAsync(email, ContrasenaNueva);
            Assert.Equal(HttpStatusCode.OK,
                (await conNueva.GetAsync("/api/v1/auth/yo")).StatusCode);
        }
        finally
        {
            await SalirAsync(usuario);
            if (conNueva is not null)
            {
                await SalirAsync(conNueva);
            }

            await SalirAsync(admin);
        }
    }

    [Fact]
    public async Task EditarSoloElNombre_NoCierraLaSesion()
    {
        var admin = await IngresarAsync("admin@siga.demo", SemillaDatos.ContrasenaDemo);
        var email = $"sesion.{Guid.NewGuid():N}@siga.test";
        var creado = await CrearUsuarioAsync(admin, email);
        var usuario = await IngresarAsync(email, Contrasena);

        try
        {
            var respuesta = await admin.PutAsJsonAsync(
                $"/api/v1/usuarios/{creado.Id}",
                new ActualizarUsuarioDto
                {
                    Id = creado.Id,
                    Version = creado.Version,
                    Nombre = "Nombre cambiado",
                    Rol = creado.Rol,
                    Activo = true,
                    EmpresaId = creado.EmpresaId
                },
                SigaApiFactory.OpcionesJson);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Equal(HttpStatusCode.OK,
                (await usuario.GetAsync("/api/v1/auth/yo")).StatusCode);
        }
        finally
        {
            await SalirAsync(usuario);
            await SalirAsync(admin);
        }
    }

    [Fact]
    public async Task DesactivarUsuario_CierraSuSesion()
    {
        var admin = await IngresarAsync("admin@siga.demo", SemillaDatos.ContrasenaDemo);
        var email = $"sesion.{Guid.NewGuid():N}@siga.test";
        var creado = await CrearUsuarioAsync(admin, email);
        var usuario = await IngresarAsync(email, Contrasena);

        try
        {
            var desactivar = await admin.DeleteAsync($"/api/v1/usuarios/{creado.Id}");
            Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

            Assert.Equal(HttpStatusCode.Unauthorized,
                (await usuario.GetAsync("/api/v1/auth/yo")).StatusCode);
        }
        finally
        {
            await SalirAsync(usuario);
            await SalirAsync(admin);
        }
    }

    private async Task<HttpClient> IngresarAsync(
        string email,
        string contrasena,
        bool forzar = false)
    {
        var cliente = _fabrica.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new IniciarSesionDto
            {
                Email = email,
                Contrasena = contrasena,
                ForzarCierreSesion = forzar
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var sesion = await respuesta.Content.ReadFromJsonAsync<RespuestaInicioSesionDto>(
            SigaApiFactory.OpcionesJson);

        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sesion!.Token);

        return cliente;
    }

    private static async Task SalirAsync(HttpClient cliente)
    {
        var respuesta = await cliente.PostAsync("/api/v1/auth/logout", null);

        // Un token reemplazado/cerrado ya no llega al servicio: el middleware
        // lo rechaza con 401. Para limpiar, ambos resultados son esperables.
        Assert.True(respuesta.StatusCode is HttpStatusCode.NoContent
                    or HttpStatusCode.Unauthorized);
    }

    private async Task<UsuarioDto> CrearUsuarioAsync(HttpClient admin, string email)
    {
        var respuesta = await admin.PostAsJsonAsync(
            "/api/v1/usuarios",
            new CrearUsuarioDto
            {
                Nombre = "Usuario de prueba de sesión",
                Email = email,
                Contrasena = Contrasena,
                Rol = RolUsuario.IngenieroAgronomo,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            },
            SigaApiFactory.OpcionesJson);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);

        var creado = await respuesta.Content.ReadFromJsonAsync<UsuarioDto>(
            SigaApiFactory.OpcionesJson);

        return creado!;
    }
}
