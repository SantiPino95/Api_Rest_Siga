using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>
/// Reglas de base de datos para las campañas: nombre único por empresa y
/// relaciones obligatorias con empresa y cultivo.
/// </summary>
public class CampanaConfiguracion : IEntityTypeConfiguration<Campana>
{
    public void Configure(EntityTypeBuilder<Campana> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);

        // No se puede borrar una empresa o un cultivo si tiene campañas asociadas.
        builder.HasOne(e => e.Empresa)
            .WithMany(e => e.Campanas)
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Cultivo)
            .WithMany(e => e.Campanas)
            .HasForeignKey(e => e.CultivoId)
            .OnDelete(DeleteBehavior.Restrict);

        // El nombre de la campaña no se repite dentro de la misma empresa.
        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
    }
}

/// <summary>
/// Reglas para la asignación de potreros a una campaña. Un potrero no puede
/// repetirse dentro de la misma campaña.
/// </summary>
public class CampanaPotreroConfiguracion : IEntityTypeConfiguration<CampanaPotrero>
{
    public void Configure(EntityTypeBuilder<CampanaPotrero> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Campana)
            .WithMany(e => e.CampanaPotreros)
            .HasForeignKey(e => e.CampanaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Potrero)
            .WithMany(e => e.CampanaPotreros)
            .HasForeignKey(e => e.PotreroId)
            .OnDelete(DeleteBehavior.Restrict);

        // La misma pareja campaña + potrero solo puede existir una vez.
        builder.HasIndex(e => new { e.CampanaId, e.PotreroId }).IsUnique();
    }
}
