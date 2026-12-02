using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApiSiga.Infrastructure.Persistencia.Configuraciones;

/// <summary>
/// Reglas para las tareas: relaciones con campaña/potrero, tipo, evento y
/// ejecutores. Incluye restricciones que la base de datos hace cumplir.
/// </summary>
public class TareaConfiguracion : IEntityTypeConfiguration<Tarea>
{
    public void Configure(EntityTypeBuilder<Tarea> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Descripcion).HasMaxLength(2000);
        builder.Property(e => e.Resultado).HasMaxLength(2000);
        builder.Property(e => e.MotivoAnulacion).HasMaxLength(500);
        builder.Property(e => e.Costo).HasPrecision(18, 2);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.CampanaPotrero)
            .WithMany(e => e.Tareas)
            .HasForeignKey(e => e.CampanaPotreroId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Evento)
            .WithMany(e => e.Tareas)
            .HasForeignKey(e => e.EventoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.TipoTarea)
            .WithMany(e => e.Tareas)
            .HasForeignKey(e => e.TipoTareaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.CreadaPor)
            .WithMany()
            .HasForeignKey(e => e.CreadaPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.AsignadaAUsuario)
            .WithMany()
            .HasForeignKey(e => e.AsignadaAUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.AsignadaAContratista)
            .WithMany(e => e.TareasAsignadas)
            .HasForeignKey(e => e.AsignadaAContratistaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.VerificadaPor)
            .WithMany()
            .HasForeignKey(e => e.VerificadaPorUsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        // Restricciones que la propia base de datos valida:
        builder.ToTable(t =>
        {
            // Una tarea se asigna a un usuario o a un contratista, nunca a ambos.
            t.HasCheckConstraint("CK_Tarea_EjecutorUnico",
                "[AsignadaAUsuarioId] IS NULL OR [AsignadaAContratistaId] IS NULL");
            // La fecha de comprobación no puede ser anterior a la de realización.
            t.HasCheckConstraint("CK_Tarea_FechasCoherentes",
                "[FechaComprobacion] IS NULL OR [FechaRealizacion] IS NULL OR [FechaComprobacion] >= [FechaRealizacion]");
        });

        builder.HasIndex(e => new { e.CampanaPotreroId, e.Estado });
    }
}

/// <summary>
/// Reglas para los insumos usados en una tarea: cantidades y costos con
/// precisión decimal. Un insumo no se repite en la misma tarea.
/// </summary>
public class TareaInsumoConfiguracion : IEntityTypeConfiguration<TareaInsumo>
{
    public void Configure(EntityTypeBuilder<TareaInsumo> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Cantidad).HasPrecision(18, 4);
        builder.Property(e => e.PrecioUnitario).HasPrecision(18, 2);
        builder.Property(e => e.CostoTotal).HasPrecision(18, 2);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Tarea)
            .WithMany(e => e.TareaInsumos)
            .HasForeignKey(e => e.TareaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Insumo)
            .WithMany(e => e.TareaInsumos)
            .HasForeignKey(e => e.InsumoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.TareaId, e.InsumoId }).IsUnique();
    }
}

/// <summary>
/// Reglas para la maquinaria usada en una tarea: horas y costos con precisión
/// decimal. Una máquina no se repite en la misma tarea.
/// </summary>
public class TareaMaquinariaConfiguracion : IEntityTypeConfiguration<TareaMaquinaria>
{
    public void Configure(EntityTypeBuilder<TareaMaquinaria> builder)
    {
        ConfiguracionComun.ConfigurarBase(builder);
        builder.Property(e => e.Horas).HasPrecision(18, 2);
        builder.Property(e => e.CostoHora).HasPrecision(18, 2);
        builder.Property(e => e.CostoTotal).HasPrecision(18, 2);

        builder.HasOne(e => e.Empresa)
            .WithMany()
            .HasForeignKey(e => e.EmpresaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Tarea)
            .WithMany(e => e.TareaMaquinarias)
            .HasForeignKey(e => e.TareaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Maquinaria)
            .WithMany(e => e.TareaMaquinarias)
            .HasForeignKey(e => e.MaquinariaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.TareaId, e.MaquinariaId }).IsUnique();
    }
}
