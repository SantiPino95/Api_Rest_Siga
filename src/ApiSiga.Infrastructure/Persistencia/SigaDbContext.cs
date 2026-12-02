using System.Linq.Expressions;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia;

/// <summary>
/// Contexto de Entity Framework Core: es la puerta de entrada a la base de datos.
/// Expone una tabla (DbSet) por cada entidad y aplica el filtro de empresa.
/// </summary>
public class SigaDbContext : DbContext
{
    private readonly IUsuarioActual _usuarioActual;

    public SigaDbContext(DbContextOptions<SigaDbContext> options, IUsuarioActual usuarioActual)
        : base(options)
    {
        _usuarioActual = usuarioActual;
    }

    /// <summary>Empresa del token. Nula para el administrador general.</summary>
    public Guid? EmpresaIdActual => _usuarioActual.EmpresaId;

    // Una propiedad por cada tabla del sistema.
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<SesionUsuario> SesionesUsuario => Set<SesionUsuario>();
    public DbSet<UsuarioAlcance> UsuarioAlcances => Set<UsuarioAlcance>();
    public DbSet<Contratista> Contratistas => Set<Contratista>();
    public DbSet<Establecimiento> Establecimientos => Set<Establecimiento>();
    public DbSet<Potrero> Potreros => Set<Potrero>();
    public DbSet<Cultivo> Cultivos => Set<Cultivo>();
    public DbSet<Campana> Campanas => Set<Campana>();
    public DbSet<CampanaPotrero> CampanaPotreros => Set<CampanaPotrero>();
    public DbSet<TipoEvento> TiposEvento => Set<TipoEvento>();
    public DbSet<Evento> Eventos => Set<Evento>();
    public DbSet<Fotografia> Fotografias => Set<Fotografia>();
    public DbSet<TipoTarea> TiposTarea => Set<TipoTarea>();
    public DbSet<Tarea> Tareas => Set<Tarea>();
    public DbSet<Insumo> Insumos => Set<Insumo>();
    public DbSet<Maquinaria> Maquinarias => Set<Maquinaria>();
    public DbSet<TareaInsumo> TareaInsumos => Set<TareaInsumo>();
    public DbSet<TareaMaquinaria> TareaMaquinarias => Set<TareaMaquinaria>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();
    public DbSet<OperacionSincronizacion> OperacionesSincronizacion => Set<OperacionSincronizacion>();

    /// <summary>
    /// Configura el modelo: lee las clases de configuración de esta misma capa
    /// y luego aplica el filtro de empresa.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Toma automáticamente todas las clases IEntityTypeConfiguration del proyecto.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SigaDbContext).Assembly);
        AplicarFiltroPorEmpresa(modelBuilder);
    }

    /// <summary>
    /// Filtro global de aislamiento. El administrador general (sin empresa) ve todo;
    /// el resto solo ve los datos de su empresa.
    /// </summary>
    private void AplicarFiltroPorEmpresa(ModelBuilder modelBuilder)
    {
        // Para toda entidad que herede de EntidadEmpresa se agrega la condición:
        // "el usuario no tiene empresa" O "la fila es de su misma empresa".
        foreach (var tipoEntidad in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(EntidadEmpresa).IsAssignableFrom(t.ClrType)))
        {
            var parametro = Expression.Parameter(tipoEntidad.ClrType, "e");
            var empresaEntidad = Expression.Convert(
                Expression.Property(parametro, nameof(EntidadEmpresa.EmpresaId)),
                typeof(Guid?));
            var empresaActual = Expression.Property(Expression.Constant(this), nameof(EmpresaIdActual));
            var sinEmpresa = Expression.Equal(empresaActual, Expression.Constant(null, typeof(Guid?)));
            var coincide = Expression.Equal(empresaEntidad, empresaActual);

            var filtro = Expression.Lambda(Expression.OrElse(sinEmpresa, coincide), parametro);
            modelBuilder.Entity(tipoEntidad.ClrType).HasQueryFilter(filtro);
        }

        // La propia empresa se filtra por su Id (no tiene EmpresaId, su Id es la empresa).
        var empresaParametro = Expression.Parameter(typeof(Empresa), "e");
        var empresaId = Expression.Convert(
            Expression.Property(empresaParametro, nameof(Empresa.Id)), typeof(Guid?));
        var empresaActualProp = Expression.Property(Expression.Constant(this), nameof(EmpresaIdActual));
        var empresaSinFiltro = Expression.Equal(empresaActualProp, Expression.Constant(null, typeof(Guid?)));
        var empresaCoincide = Expression.Equal(empresaId, empresaActualProp);
        modelBuilder.Entity<Empresa>()
            .HasQueryFilter(Expression.Lambda(Expression.OrElse(empresaSinFiltro, empresaCoincide), empresaParametro));

        // Usuario no hereda de EntidadEmpresa porque el administrador general no tiene
        // empresa, pero igual necesita aislamiento: el admin general ve todo y el resto
        // solo los usuarios de su propia empresa.
        var usuarioParametro = Expression.Parameter(typeof(Usuario), "e");
        var usuarioEmpresa = Expression.Convert(
            Expression.Property(usuarioParametro, nameof(Usuario.EmpresaId)), typeof(Guid?));
        modelBuilder.Entity<Usuario>().HasQueryFilter(Expression.Lambda(
            Expression.OrElse(empresaSinFiltro, Expression.Equal(usuarioEmpresa, empresaActualProp)),
            usuarioParametro));

        // Los alcances (empresa/establecimiento) siguen la misma regla.
        var alcanceParametro = Expression.Parameter(typeof(UsuarioAlcance), "e");
        var alcanceEmpresa = Expression.Convert(
            Expression.Property(alcanceParametro, nameof(UsuarioAlcance.EmpresaId)), typeof(Guid?));
        modelBuilder.Entity<UsuarioAlcance>().HasQueryFilter(Expression.Lambda(
            Expression.OrElse(empresaSinFiltro, Expression.Equal(alcanceEmpresa, empresaActualProp)),
            alcanceParametro));
    }
}
