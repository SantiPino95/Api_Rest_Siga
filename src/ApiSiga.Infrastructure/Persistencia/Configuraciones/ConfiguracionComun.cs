using ApiSiga.Core.Abstracciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>
/// Configuración compartida por casi todas las entidades: clave primaria,
/// control de concurrencia por versión y longitudes de auditoría.
/// </summary>
internal static class ConfiguracionComun
{
    /// <summary>Longitud estándar para nombres.</summary>
    public const int LongitudNombre = 100;

    /// <summary>Longitud estándar para textos descriptivos.</summary>
    public const int LongitudTexto = 500;

    /// <summary>
    /// Aplica lo común a cualquier entidad: Id como clave, Version como token de
    /// concurrencia (evita pisar cambios de otro usuario) y límites de los campos de auditoría.
    /// </summary>
    public static void ConfigurarBase<T>(EntityTypeBuilder<T> builder) where T : EntidadBase
    {
        builder.HasKey(e => e.Id);
        // IsConcurrencyToken: si la versión cambió en la base, el guardado falla con 409.
        builder.Property(e => e.Version).IsConcurrencyToken();
        builder.Property(e => e.CreadoPor).HasMaxLength(256);
        builder.Property(e => e.ActualizadoPor).HasMaxLength(256);
    }

    /// <summary>Configura un campo de dinero con dos decimales.</summary>
    public static void ConfigurarDinero<T>(EntityTypeBuilder<T> builder, string propiedad) where T : class
    {
        builder.Property(propiedad).HasPrecision(18, 2);
    }
}
