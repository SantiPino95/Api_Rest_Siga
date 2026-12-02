using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>Reglas para la empresa (raíz del sistema).</summary>
public class EmpresaConfiguracion : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);

        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);
        builder.Property(e => e.RazonSocial).HasMaxLength(150);
        builder.HasIndex(e => e.Nombre);
    }
}

/// <summary>Reglas para los establecimientos: nombre único dentro de cada empresa.</summary>
public class EstablecimientoConfiguracion : IEntityTypeConfiguration<Establecimiento>
{
    public void Configure(EntityTypeBuilder<Establecimiento> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);

        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);
        builder.Property(e => e.Ubicacion).HasMaxLength(200);
        builder.Property(e => e.Responsables).HasMaxLength(ConfiguracionComun.LongitudTexto);

        builder.HasOne(e => e.Empresa)
            .WithMany(e => e.Establecimientos)
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
    }
}

/// <summary>Reglas para los potreros: nombre único dentro de cada establecimiento.</summary>
public class PotreroConfiguracion : IEntityTypeConfiguration<Potrero>
{
    public void Configure(EntityTypeBuilder<Potrero> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);

        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);
        builder.Property(e => e.Limites).HasMaxLength(1000);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Establecimiento)
            .WithMany(e => e.Potreros)
            .HasForeignKey(e => e.EstablecimientoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EstablecimientoId, e.Nombre }).IsUnique();
    }
}
