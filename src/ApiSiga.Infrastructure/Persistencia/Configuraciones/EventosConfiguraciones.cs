using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>
/// Reglas para los eventos de campo: relaciones con campaña/potrero, tipo y
/// usuario, e índice para consultar por potrero y fecha.
/// </summary>
public class EventoConfiguracion : IEntityTypeConfiguration<Evento>
{
    public void Configure(EntityTypeBuilder<Evento> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Descripcion).HasMaxLength(2000);
        builder.Property(e => e.Ubicacion).HasMaxLength(300);
        builder.Property(e => e.MotivoAnulacion).HasMaxLength(500);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.CampanaPotrero)
            .WithMany(e => e.Eventos)
            .HasForeignKey(e => e.CampanaPotreroId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.TipoEvento)
            .WithMany(e => e.Eventos)
            .HasForeignKey(e => e.TipoEventoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Usuario)
            .WithMany()
            .HasForeignKey(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.CampanaPotreroId, e.Fecha });
    }
}

/// <summary>
/// Reglas para las fotografías: archivo y hash obligatorios, vínculo con el
/// evento y el usuario que la subió.
/// </summary>
public class FotografiaConfiguracion : IEntityTypeConfiguration<Fotografia>
{
    public void Configure(EntityTypeBuilder<Fotografia> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Archivo).IsRequired().HasMaxLength(500);
        builder.Property(e => e.Hash).IsRequired().HasMaxLength(128);
        builder.Property(e => e.MotivoOcultamiento).HasMaxLength(500);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Evento)
            .WithMany(e => e.Fotografias)
            .HasForeignKey(e => e.EventoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Usuario)
            .WithMany()
            .HasForeignKey(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.EventoId);
    }
}
