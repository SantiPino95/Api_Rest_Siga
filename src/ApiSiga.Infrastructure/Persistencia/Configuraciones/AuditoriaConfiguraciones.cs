using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>
/// Reglas de base de datos para la bitácora de auditoría: longitud de textos e
/// índices para buscar por entidad y por fecha.
/// </summary>
public class AuditoriaConfiguracion : IEntityTypeConfiguration<Auditoria>
{
    public void Configure(EntityTypeBuilder<Auditoria> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Entidad).IsRequired().HasMaxLength(100);
        // El enum se guarda como texto legible ("Alta", "Edicion", ...).
        builder.Property(e => e.Accion).HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.DatosAnteriores);
        builder.Property(e => e.DatosNuevos);

        // Índices para filtrar la bitácora por entidad y por fecha.
        builder.HasIndex(e => new { e.Entidad, e.EntidadId });
        builder.HasIndex(e => e.FechaHoraUtc);
    }
}

/// <summary>
/// Reglas para el registro de operaciones de sincronización offline.
/// La clave de idempotencia es única para no procesar dos veces el mismo cambio.
/// </summary>
public class OperacionSincronizacionConfiguracion : IEntityTypeConfiguration<OperacionSincronizacion>
{
    public void Configure(EntityTypeBuilder<OperacionSincronizacion> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Entidad).IsRequired().HasMaxLength(100);
        builder.Property(e => e.ClaveIdempotencia).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Resultado).HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.Detalle).HasMaxLength(1000);

        // La clave no se puede repetir: garantiza la idempotencia a nivel de base.
        builder.HasIndex(e => e.ClaveIdempotencia).IsUnique();
        builder.HasIndex(e => e.FechaHoraUtc);
    }
}
