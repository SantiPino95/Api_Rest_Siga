using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>
/// Reglas para los usuarios: correo único, rol guardado como texto y relación
/// opcional con la empresa (el administrador general no tiene empresa).
/// </summary>
public class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);

        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);
        builder.Property(e => e.Email).IsRequired().HasMaxLength(256);
        builder.Property(e => e.HashContrasena).IsRequired().HasMaxLength(512);
        // El rol se guarda como texto para que la base sea legible.
        builder.Property(e => e.Rol).HasConversion<string>().HasMaxLength(40);

        // No puede haber dos usuarios con el mismo correo.
        builder.HasIndex(e => e.Email).IsUnique();

        builder.HasOne(e => e.Empresa)
            .WithMany(e => e.Usuarios)
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Reglas para la sesión única: una fila por usuario y un token (jti) único.
/// Así, aunque dos logins lleguen al mismo tiempo, solo uno queda vigente.
/// </summary>
public class SesionUsuarioConfiguracion : IEntityTypeConfiguration<SesionUsuario>
{
    public void Configure(EntityTypeBuilder<SesionUsuario> builder)
    {
        // Una sola fila por usuario: el índice es la garantía de sesión única
        // incluso si dos logins llegan al mismo tiempo.
        builder.HasKey(e => e.UsuarioId);

        builder.Property(e => e.TokenId).IsRequired();
        builder.Property(e => e.IniciadaUtc).IsRequired();
        builder.Property(e => e.ExpiraUtc).IsRequired();
        builder.Property(e => e.DireccionIp).HasMaxLength(64);
        builder.Property(e => e.AgenteUsuario).HasMaxLength(512);

        builder.HasIndex(e => e.TokenId).IsUnique();

        builder.HasOne(e => e.Usuario)
            .WithOne()
            .HasForeignKey<SesionUsuario>(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>
/// Reglas para los alcances de usuario (empresa y establecimientos permitidos).
/// La combinación usuario + empresa + establecimiento es única.
/// </summary>
public class UsuarioAlcanceConfiguracion : IEntityTypeConfiguration<UsuarioAlcance>
{
    public void Configure(EntityTypeBuilder<UsuarioAlcance> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);

        builder.HasOne(e => e.Usuario)
            .WithMany(e => e.Alcances)
            .HasForeignKey(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Establecimiento)
            .WithMany()
            .HasForeignKey(e => e.EstablecimientoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.UsuarioId, e.EmpresaId, e.EstablecimientoId }).IsUnique();
    }
}

/// <summary>
/// Reglas para los contratistas: nombre único por empresa y vínculo opcional
/// con un usuario. Un usuario no puede estar vinculado a dos contratistas.
/// </summary>
public class ContratistaConfiguracion : IEntityTypeConfiguration<Contratista>
{
    public void Configure(EntityTypeBuilder<Contratista> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);

        builder.Property(e => e.Nombre).IsRequired().HasMaxLength(ConfiguracionComun.LongitudNombre);

        builder.HasOne(e => e.Empresa)
            .WithMany(e => e.Contratistas)
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Usuario)
            .WithMany(e => e.Contratistas)
            .HasForeignKey(e => e.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.EmpresaId, e.Nombre }).IsUnique();
        // El índice único ignora los nulos: varios contratistas pueden no tener usuario.
        builder.HasIndex(e => e.UsuarioId).IsUnique().HasFilter("[UsuarioId] IS NOT NULL");
    }
}
