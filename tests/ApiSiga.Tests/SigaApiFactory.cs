using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ApiSiga.Contracts.Auth;
using ApiSiga.Infrastructure.Persistencia;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ApiSiga.Tests;

/// <summary>
/// Levanta la API real contra una base SQLite en memoria y comparte la semilla.
/// </summary>
public class SigaApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _conexion;

    public static readonly JsonSerializerOptions OpcionesJson = CrearOpciones();

    public string RutaFotos { get; } =
        Path.Combine(Path.GetTempPath(), $"ApiSigaFotosTests-{Guid.NewGuid():N}");

    public SigaApiFactory()
    {
        _conexion = new SqliteConnection("DataSource=:memory:");
        _conexion.Open();
        Directory.CreateDirectory(RutaFotos);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration(configuracion =>
            configuracion.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Almacenamiento:RutaFotos"] = RutaFotos,

                // Muchas pruebas ingresan varias veces con el mismo usuario de la
                // semilla. En la suite se usa "última sesión gana" para no encadenar
                // bloqueos; las pruebas de sesión única lo sobrescriben.
                ["SesionUnica:Modo"] = "Reemplazar"
            }));

        builder.ConfigureServices(servicios =>
        {
            foreach (var descriptor in servicios
                         .Where(d => d.ServiceType == typeof(DbContextOptions<SigaDbContext>)
                                     || (d.ServiceType.IsGenericType
                                         && d.ServiceType.GetGenericArguments().Contains(typeof(SigaDbContext))))
                         .ToList())
            {
                servicios.Remove(descriptor);
            }

            servicios.AddDbContext<SigaDbContext>((proveedor, opciones) =>
                opciones.UseSqlite(_conexion)
                    .AddInterceptors(proveedor.GetRequiredService<AuditoriaInterceptor>()));
        });
    }

    /// <summary>
    /// Crea un cliente HTTP ya autenticado: hace login con el correo indicado y
    /// deja el token en la cabecera Authorization.
    /// </summary>
    public async Task<HttpClient> ClienteAutenticadoAsync(string email)
    {
        var cliente = CreateClient();
        var respuesta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new IniciarSesionDto { Email = email, Contrasena = SemillaDatos.ContrasenaDemo },
            OpcionesJson);

        respuesta.EnsureSuccessStatusCode();

        var sesion = await respuesta.Content.ReadFromJsonAsync<RespuestaInicioSesionDto>(OpcionesJson);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion!.Token);
        return cliente;
    }

    /// <summary>Abre un alcance de servicios para consultar la base directamente.</summary>
    public IServiceScope CrearAlcance() => Services.CreateScope();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _conexion.Dispose();
        }
    }

    private static JsonSerializerOptions CrearOpciones()
    {
        var opciones = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opciones.Converters.Add(new JsonStringEnumConverter());
        return opciones;
    }
}
