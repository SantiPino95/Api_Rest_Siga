using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>Reglas para los cultivos: nombre único por empresa.</summary>
public class CultivoConfiguracion : IEntityTypeConfiguration<Cultivo>
{
    public void Configure(EntityTypeBuilder<Cultivo> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);

        builder.HasOne(e => e.Empresa)
            .WithMany(e => e.Cultivos)
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
    }
}

/// <summary>Reglas para los tipos de evento: nombre único por empresa.</summary>
public class TipoEventoConfiguracion : IEntityTypeConfiguration<TipoEvento>
{
    public void Configure(EntityTypeBuilder<TipoEvento> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
    }
}

/// <summary>Reglas para los tipos de tarea: nombre único por empresa.</summary>
public class TipoTareaConfiguracion : IEntityTypeConfiguration<TipoTarea>
{
    public void Configure(EntityTypeBuilder<TipoTarea> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
    }
}

/// <summary>Reglas para los insumos: nombre único por empresa y precios con dos decimales.</summary>
public class InsumoConfiguracion : IEntityTypeConfiguration<Insumo>
{
    public void Configure(EntityTypeBuilder<Insumo> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);
        builder.Property(e => e.Unidad).IsRequired().HasMaxLength(30);
        // decimal(18,2): hasta 18 dígitos, 2 decimales.
        builder.Property(e => e.PrecioUnitario).HasPrecision(18, 2);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
    }
}

/// <summary>Reglas para la maquinaria: nombre único por empresa, identificación y costo por hora.</summary>
public class MaquinariaConfiguracion : IEntityTypeConfiguration<Maquinaria>
{
    public void Configure(EntityTypeBuilder<Maquinaria> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);
        builder.Property(e => e.Identificacion).HasMaxLength(60);
        builder.Property(e => e.CostoHora).HasPrecision(18, 2);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
    }
}
