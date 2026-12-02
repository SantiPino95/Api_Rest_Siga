using System.Text;
using ApiSiga.Api.Servicios;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Repositorios;
using ApiSiga.Core.Servicios;
using ApiSiga.Core.Servicios.Comun;
using ApiSiga.Core.Servicios.Implementaciones;
using ApiSiga.Infrastructure.Persistencia;
using ApiSiga.Infrastructure.Persistencia.Repositorios;
using ApiSiga.Infrastructure.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

// Punto de entrada de la API: aquí se registran los servicios, se configura
// la seguridad, se prepara la base de datos y se arma el pipeline de peticiones.
var builder = WebApplication.CreateBuilder(args);

// Identidad de la petición y acceso a datos
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, ContextoUsuario>();
builder.Services.AddScoped<IContextoSesion, ContextoSesion>();

var cadenaConexion = builder.Configuration.GetConnectionString("SigaDb")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'SigaDb'.");

builder.Services.AddScoped<AuditoriaInterceptor>();
builder.Services.AddDbContext<SigaDbContext>((proveedor, opciones) =>
    opciones.UseSqlServer(cadenaConexion)
        .AddInterceptors(proveedor.GetRequiredService<AuditoriaInterceptor>()));

// Repositorios (Infrastructure) y servicios de aplicación (Core).
// Los controladores dependen solo de las interfaces de servicio.
builder.Services.AddScoped<IRepositorioEmpresas, RepositorioEmpresas>();
builder.Services.AddScoped<IRepositorioEstablecimientos, RepositorioEstablecimientos>();
builder.Services.AddScoped<IRepositorioPotreros, RepositorioPotreros>();
builder.Services.AddScoped<IRepositorioCultivos, RepositorioCultivos>();
builder.Services.AddScoped<IRepositorioCampanas, RepositorioCampanas>();
builder.Services.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();
builder.Services.AddScoped<IRepositorioSesiones, RepositorioSesiones>();
builder.Services.AddScoped<IRepositorioContratistas, RepositorioContratistas>();
builder.Services.AddScoped<IRepositorioTiposEvento, RepositorioTiposEvento>();
builder.Services.AddScoped<IRepositorioTiposTarea, RepositorioTiposTarea>();
builder.Services.AddScoped<IRepositorioEventos, RepositorioEventos>();
builder.Services.AddScoped<IRepositorioFotografias, RepositorioFotografias>();
builder.Services.AddScoped<IRepositorioTareas, RepositorioTareas>();
builder.Services.AddScoped<IRepositorioInsumos, RepositorioInsumos>();
builder.Services.AddScoped<IRepositorioMaquinaria, RepositorioMaquinaria>();
builder.Services.AddScoped<IRepositorioAuditoria, RepositorioAuditoria>();
builder.Services.AddScoped<IRepositorioOperacionesSincronizacion, RepositorioOperacionesSincronizacion>();
builder.Services.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();

// Almacenamiento de binarios (fotos). La base solo guarda la referencia y el hash.
builder.Services.AddSingleton<IAlmacenamientoFotos, AlmacenamientoFotosLocal>();

builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();
builder.Services.AddScoped<IServicioEmpresas, ServicioEmpresas>();
builder.Services.AddScoped<IServicioEstablecimientos, ServicioEstablecimientos>();
builder.Services.AddScoped<IServicioPotreros, ServicioPotreros>();
builder.Services.AddScoped<IServicioCultivos, ServicioCultivos>();
builder.Services.AddScoped<IServicioCampanas, ServicioCampanas>();
builder.Services.AddScoped<IServicioUsuarios, ServicioUsuarios>();
builder.Services.AddScoped<IServicioSincronizacion, ServicioSincronizacion>();
builder.Services.AddScoped<IServicioTiposEvento, ServicioTiposEvento>();
builder.Services.AddScoped<IServicioTiposTarea, ServicioTiposTarea>();
builder.Services.AddScoped<IServicioEventos, ServicioEventos>();
builder.Services.AddScoped<IServicioTareas, ServicioTareas>();
builder.Services.AddScoped<IServicioInsumos, ServicioInsumos>();
builder.Services.AddScoped<IServicioMaquinaria, ServicioMaquinaria>();
builder.Services.AddScoped<IServicioContratistas, ServicioContratistas>();
builder.Services.AddScoped<IServicioReportes, ServicioReportes>();
builder.Services.AddScoped<IServicioAuditoria, ServicioAuditoria>();

// Seguridad
// Las contraseñas se hashean con PBKDF2 y el token JWT se firma con la clave configurada.
builder.Services.AddSingleton<IServicioHashContrasena, ServicioHashContrasena>();
builder.Services.AddScoped<IGeneradorTokenJwt, GeneradorTokenJwt>();
builder.Services.Configure<OpcionesJwt>(builder.Configuration.GetSection(OpcionesJwt.Seccion));

// Se resuelve desde el IConfiguration ya construido: de esta forma los tests
// pueden sobrescribir "SesionUnica:Modo" al levantar la fábrica.
builder.Services.AddSingleton(proveedor =>
    proveedor.GetRequiredService<IConfiguration>()
        .GetSection(OpcionesSesionUnica.Seccion)
        .Get<OpcionesSesionUnica>() ?? new OpcionesSesionUnica());

var jwt = builder.Configuration.GetSection(OpcionesJwt.Seccion).Get<OpcionesJwt>()
    ?? throw new InvalidOperationException("Falta la sección 'Jwt'.");

if (Encoding.UTF8.GetByteCount(jwt.Clave) < 32)
{
    // Una clave corta debilita la firma: se corta el arranque con un error claro.
    throw new InvalidOperationException("La clave JWT debe tener al menos 32 bytes.");
}

// Configuración del middleware que valida el token en cada petición.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Emisor,
            ValidateAudience = true,
            ValidAudience = jwt.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Clave)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

// Controladores y documentación
// Los enums viajan como texto ("Planificada") en lugar de números.
builder.Services.AddControllers()
    .AddJsonOptions(opciones =>
        opciones.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opciones =>
{
    opciones.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SIGA API",
        Version = "v1",
        Description = "API del Sistema Integral de Gestión Agropecuaria. Web y móvil consumen los mismos endpoints."
    });

    opciones.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegá el token obtenido en /api/v1/auth/login."
    });

    opciones.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", documento, null)] = new List<string>()
    });
});

// CORS para la web Blazor en desarrollo
var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>()
    ?? ["http://localhost:5021", "https://localhost:7141"];

builder.Services.AddCors(opciones => opciones.AddDefaultPolicy(politica =>
    politica.WithOrigins(origenes).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Debe ir antes de cualquier middleware que pueda lanzar errores de aplicación.
app.UseMiddleware<ManejadorErroresMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(opciones =>
    {
        opciones.SwaggerEndpoint("/swagger/v1/swagger.json", "SIGA API v1");
        opciones.RoutePrefix = "swagger";
    });
}
else
{
    app.UseHsts();
}

// Base de datos y datos demo
// Al arrancar se aplican las migraciones pendientes y se cargan los datos de ejemplo.
await using (var alcance = app.Services.CreateAsyncScope())
{
    var db = alcance.ServiceProvider.GetRequiredService<SigaDbContext>();

    if (db.Database.IsSqlServer())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }

    var hash = alcance.ServiceProvider.GetRequiredService<IServicioHashContrasena>();
    await SemillaDatos.SembrarAsync(db, hash);
}

// Pipeline: primero CORS, luego autenticación, validación de sesión única y autorización.
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<ValidacionSesionMiddleware>();
app.UseAuthorization();

// Rutas: controladores, redirección a Swagger y endpoint de salud.
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/salud", () => Results.Ok(new { estado = "ok", servicio = "ApiSiga" }))
    .AllowAnonymous()
    .ExcludeFromDescription();

app.Run();

public partial class Program;

// partial vacío: permite que el proyecto de pruebas use WebApplicationFactory<Program>.
