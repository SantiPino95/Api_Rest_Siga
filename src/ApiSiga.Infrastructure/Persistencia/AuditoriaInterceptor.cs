using System.Text.Json;
using ApiSiga.Contracts;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ApiSiga.Infrastructure.Persistencia;

/// <summary>
/// Completa los campos de auditoría, incrementa la versión y deja el registro de cambios.
/// Se ejecuta automáticamente antes de cada SaveChanges.
/// </summary>
public sealed class AuditoriaInterceptor : SaveChangesInterceptor
{
    private readonly IUsuarioActual _usuarioActual;

    public AuditoriaInterceptor(IUsuarioActual usuarioActual)
    {
        _usuarioActual = usuarioActual;
    }

    /// <summary>Versión síncrona del interceptor.</summary>
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        Procesar(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    /// <summary>Versión asíncrona del interceptor.</summary>
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Procesar(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>
    /// Recorre las entidades modificadas y, según su estado (alta, edición o baja),
    /// completa fechas, usuario, versión y crea la fila de auditoría correspondiente.
    /// </summary>
    private void Procesar(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var ahora = DateTime.UtcNow;
        var usuario = _usuarioActual.Email ?? "sistema";
        var auditorias = new List<Auditoria>();

        // Se materializa la lista antes de agregar filas de auditoría para no
        // modificar el ChangeTracker mientras se enumera.
        var entradas = context.ChangeTracker.Entries<IEntidadAuditable>().ToList();

        foreach (var entrada in entradas)
        {
            switch (entrada.State)
            {
                case EntityState.Added:
                    // Alta: se registra fecha de creación, autor y versión inicial.
                    entrada.Entity.FechaCreacion = entrada.Entity.FechaCreacion == default
                        ? ahora
                        : entrada.Entity.FechaCreacion;
                    entrada.Entity.CreadoPor = usuario;
                    entrada.Entity.Version = 1;
                    auditorias.Add(CrearAuditoria(entrada, AccionAuditoria.Alta, null, ahora));
                    break;

                case EntityState.Modified:
                    // Edición: se actualizan fecha/autor y se sube la versión.
                    entrada.Entity.FechaActualizacion = ahora;
                    entrada.Entity.ActualizadoPor = usuario;
                    entrada.Entity.Version += 1;
                    auditorias.Add(CrearAuditoria(
                        entrada,
                        AccionAuditoria.Edicion,
                        Serializar(ValoresOriginales(entrada)),
                        ahora));
                    break;

                case EntityState.Deleted:
                    // Baja: se guardan los valores previos.
                    auditorias.Add(CrearAuditoria(
                        entrada,
                        AccionAuditoria.Desactivacion,
                        Serializar(ValoresOriginales(entrada)),
                        ahora));
                    break;
            }
        }

        if (auditorias.Count > 0)
        {
            context.Set<Auditoria>().AddRange(auditorias);
        }
    }

    /// <summary>Construye una fila de auditoría a partir de una entidad modificada.</summary>
    private Auditoria CrearAuditoria(
        EntityEntry<IEntidadAuditable> entrada,
        AccionAuditoria accion,
        string? anteriores,
        DateTime ahora)
    {
        // Se intenta obtener EmpresaId; algunas entidades (por ejemplo Empresa) no la tienen.
        var propiedadEmpresa = entrada.Metadata.FindProperty("EmpresaId");
        var empresaId = propiedadEmpresa is null
            ? (Guid?)null
            : (Guid?)entrada.Property("EmpresaId").CurrentValue;

        return new Auditoria
        {
            EmpresaId = empresaId,
            UsuarioId = _usuarioActual.UsuarioId,
            FechaHoraUtc = ahora,
            Entidad = entrada.Metadata.ClrType.Name,
            EntidadId = entrada.Entity.Id,
            Accion = accion,
            DatosAnteriores = anteriores,
            DatosNuevos = Serializar(ValoresActuales(entrada))
        };
    }

    /// <summary>Valores actuales de la entidad, excluyendo campos sensibles.</summary>
    private static Dictionary<string, object?> ValoresActuales(EntityEntry entrada) =>
        entrada.Properties
            .Where(p => !EsPropiedadSensible(p.Metadata.Name))
            .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);

    /// <summary>Valores originales (antes de la edición), excluyendo campos sensibles.</summary>
    private static Dictionary<string, object?> ValoresOriginales(EntityEntry entrada) =>
        entrada.Properties
            .Where(p => !EsPropiedadSensible(p.Metadata.Name))
            .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);

    /// <summary>Indica si un campo no debe quedar guardado en la auditoría.</summary>
    private static bool EsPropiedadSensible(string nombre) =>
        nombre is "HashContrasena";

    /// <summary>Convierte los valores a JSON para guardarlos en la auditoría.</summary>
    private static string Serializar(Dictionary<string, object?> valores) =>
        JsonSerializer.Serialize(valores);
}
