using ApiSiga.Contracts;
using ApiSiga.Contracts.Seguridad;
using ApiSiga.Core.Abstracciones;
using ApiSiga.Core.Entidades;
using ApiSiga.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ApiSiga.Infrastructure.Persistencia;

/// <summary>
/// Datos demo. Los identificadores son fijos para que la web y el móvil puedan
/// referenciarlos y para que las pruebas sean reproducibles.
/// Contraseña de todos los usuarios: siga2026
/// </summary>
/// <remarks>
/// La siembra es idempotente: agrega cada registro solo si su identificador fijo
/// todavía no existe. Así una base ya creada recibe los datos demo nuevos sin
/// duplicar ni pisar los registros existentes.
/// </remarks>
public static class SemillaDatos
{
    public const string ContrasenaDemo = "siga2026";

    /// <summary>
    /// Inserta los datos de ejemplo que falten. Se puede llamar varias veces:
    /// solo agrega lo que todavía no existe.
    /// </summary>
    public static async Task SembrarAsync(
        SigaDbContext db,
        IServicioHashContrasena hash,
        CancellationToken cancellationToken = default)
    {
        // Todos los usuarios demo comparten la misma contraseña, ya hasheada.
        var clave = hash.Hashear(ContrasenaDemo);

        // Empresas demo: dos empresas para probar el aislamiento de datos.
        await SembrarPorIdAsync(db.Empresas, cancellationToken,
            new Empresa
            {
                Id = IdsSemilla.EmpresaAgroSur,
                Nombre = "Agro del Sur",
                RazonSocial = "Agro del Sur S.A.",
                Activo = true
            },
            new Empresa
            {
                Id = IdsSemilla.EmpresaCampoNorte,
                Nombre = "Campo Norte",
                RazonSocial = "Campo Norte S.R.L.",
                Activo = true
            });

        // Establecimientos: uno por empresa.
        await SembrarPorIdAsync(db.Establecimientos, cancellationToken,
            new Establecimiento
            {
                Id = IdsSemilla.EstablecimientoLaEsperanza,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "La Esperanza",
                Ubicacion = "Ruta 8 km 120, Lavalleja",
                Responsables = "Ing. Laura Méndez",
                SuperficieHa = 420,
                Activo = true
            },
            new Establecimiento
            {
                Id = IdsSemilla.EstablecimientoElOmbu,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                Nombre = "El Ombú",
                Ubicacion = "Ruta 5 km 45, Durazno",
                Responsables = "Ing. Martín Silva",
                SuperficieHa = 310,
                Activo = true
            });

        // Potreros: dos en La Esperanza y uno en El Ombú.
        await SembrarPorIdAsync(db.Potreros, cancellationToken,
            new Potrero
            {
                Id = IdsSemilla.PotreroNorte,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                EstablecimientoId = IdsSemilla.EstablecimientoLaEsperanza,
                Nombre = "Potrero Norte",
                SuperficieHa = 120,
                Limites = "Alambrado perimetral norte y camino vecinal",
                Activo = true
            },
            new Potrero
            {
                Id = IdsSemilla.PotreroSur,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                EstablecimientoId = IdsSemilla.EstablecimientoLaEsperanza,
                Nombre = "Potrero Sur",
                SuperficieHa = 150,
                Limites = "Arroyo y alambrado divisorio",
                Activo = true
            },
            new Potrero
            {
                Id = IdsSemilla.PotreroEste,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                EstablecimientoId = IdsSemilla.EstablecimientoElOmbu,
                Nombre = "Potrero Este",
                SuperficieHa = 200,
                Limites = "Camino de acceso y monte natural",
                Activo = true
            });

        // Catálogo de cultivos.
        await SembrarPorIdAsync(db.Cultivos, cancellationToken,
            new Cultivo
            {
                Id = IdsSemilla.CultivoSoja,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Soja",
                Activo = true
            },
            new Cultivo
            {
                Id = IdsSemilla.CultivoTrigo,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Trigo",
                Activo = true
            },
            new Cultivo
            {
                Id = IdsSemilla.CultivoMaiz,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                Nombre = "Maíz",
                Activo = true
            });

        // Catálogo de tipos de evento.
        await SembrarPorIdAsync(db.TiposEvento, cancellationToken,
            new TipoEvento
            {
                Id = IdsSemilla.TipoEventoSiembra,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Siembra",
                Activo = true
            },
            new TipoEvento
            {
                Id = IdsSemilla.TipoEventoAplicacion,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Aplicación",
                Activo = true
            },
            new TipoEvento
            {
                Id = IdsSemilla.TipoEventoCosecha,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Cosecha",
                Activo = true
            });

        // Catálogo de tipos de tarea.
        await SembrarPorIdAsync(db.TiposTarea, cancellationToken,
            new TipoTarea
            {
                Id = IdsSemilla.TipoTareaPulverizacion,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Pulverización",
                Activo = true
            },
            new TipoTarea
            {
                Id = IdsSemilla.TipoTareaFertilizacion,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Fertilización",
                Activo = true
            },
            new TipoTarea
            {
                Id = IdsSemilla.TipoTareaCosecha,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Cosecha",
                Activo = true
            });

        // Insumos y maquinaria con precio/costo para calcular tareas.
        await SembrarPorIdAsync(db.Insumos, cancellationToken,
            new Insumo
            {
                Id = IdsSemilla.InsumoGlifosato,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Glifosato",
                Unidad = "litro",
                PrecioUnitario = 8.50m,
                Activo = true
            },
            new Insumo
            {
                Id = IdsSemilla.InsumoUrea,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                Nombre = "Urea",
                Unidad = "kg",
                PrecioUnitario = 1.20m,
                Activo = true
            });

        await SembrarPorIdAsync(db.Maquinarias, cancellationToken,
            new Maquinaria
            {
                Id = IdsSemilla.MaquinariaPulverizadora,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Pulverizadora autopropulsada",
                Identificacion = "PUL-001",
                CostoHora = 45m,
                Activo = true
            },
            new Maquinaria
            {
                Id = IdsSemilla.MaquinariaTractor,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                Nombre = "Tractor",
                Identificacion = "TR-200",
                CostoHora = 60m,
                Activo = true
            });

        // Usuarios demo, uno por cada rol importante del sistema.
        await SembrarPorIdAsync(db.Usuarios, cancellationToken,
            new Usuario
            {
                Id = IdsSemilla.UsuarioAdmin,
                Nombre = "Administrador general",
                Email = "admin@siga.demo",
                HashContrasena = clave,
                Rol = RolUsuario.AdministradorGeneral,
                EmpresaId = null,
                Activo = true
            },
            new Usuario
            {
                Id = IdsSemilla.UsuarioEmpresa,
                Nombre = "Administrador Agro del Sur",
                Email = "empresa@siga.demo",
                HashContrasena = clave,
                Rol = RolUsuario.AdministradorEmpresa,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Activo = true
            },
            new Usuario
            {
                Id = IdsSemilla.UsuarioIngeniero,
                Nombre = "Ing. Laura Méndez",
                Email = "ingeniero@siga.demo",
                HashContrasena = clave,
                Rol = RolUsuario.IngenieroAgronomo,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Activo = true
            },
            new Usuario
            {
                Id = IdsSemilla.UsuarioOperario,
                Nombre = "Operario de campo",
                Email = "operario@siga.demo",
                HashContrasena = clave,
                Rol = RolUsuario.OperarioCampo,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Activo = true
            },
            new Usuario
            {
                Id = IdsSemilla.UsuarioEmpresaNorte,
                Nombre = "Administrador Campo Norte",
                Email = "empresa2@siga.demo",
                HashContrasena = clave,
                Rol = RolUsuario.AdministradorEmpresa,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                Activo = true
            },
            new Usuario
            {
                Id = IdsSemilla.UsuarioContratista,
                Nombre = "Contratista Demo",
                Email = "contratista@siga.demo",
                HashContrasena = clave,
                Rol = RolUsuario.Contratista,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Activo = true
            });

        // Alcances: qué empresa y establecimientos puede ver cada usuario.
        await SembrarAlcancesAsync(db, cancellationToken);

        // Contratista demo vinculado al usuario contratista.
        await SembrarPorIdAsync(db.Contratistas, cancellationToken,
            new Contratista
            {
                Id = IdsSemilla.ContratistaDemo,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Contratista Demo",
                UsuarioId = IdsSemilla.UsuarioContratista,
                Activo = true
            });

        // Campañas demo con sus potreros.
        await SembrarPorIdAsync(db.Campanas, cancellationToken,
            new Campana
            {
                Id = IdsSemilla.CampanaSoja2026,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                Nombre = "Soja 2026",
                CultivoId = IdsSemilla.CultivoSoja,
                FechaInicio = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2027, 4, 30, 0, 0, 0, DateTimeKind.Utc),
                Estado = EstadoCampana.Activa
            },
            new Campana
            {
                Id = IdsSemilla.CampanaMaiz2026,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                Nombre = "Maíz 2026",
                CultivoId = IdsSemilla.CultivoMaiz,
                FechaInicio = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2027, 3, 31, 0, 0, 0, DateTimeKind.Utc),
                Estado = EstadoCampana.Activa
            });

        // Asignación de potreros a cada campaña.
        await SembrarPorIdAsync(db.CampanaPotreros, cancellationToken,
            new CampanaPotrero
            {
                Id = IdsSemilla.CampanaPotreroSojaNorte,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                CampanaId = IdsSemilla.CampanaSoja2026,
                PotreroId = IdsSemilla.PotreroNorte,
                FechaInicio = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2027, 4, 30, 0, 0, 0, DateTimeKind.Utc),
                Estado = EstadoCampana.Activa
            },
            new CampanaPotrero
            {
                Id = IdsSemilla.CampanaPotreroSojaSur,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                CampanaId = IdsSemilla.CampanaSoja2026,
                PotreroId = IdsSemilla.PotreroSur,
                FechaInicio = new DateTime(2026, 9, 15, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2027, 4, 30, 0, 0, 0, DateTimeKind.Utc),
                Estado = EstadoCampana.Planificada
            },
            new CampanaPotrero
            {
                Id = IdsSemilla.CampanaPotreroMaizEste,
                EmpresaId = IdsSemilla.EmpresaCampoNorte,
                CampanaId = IdsSemilla.CampanaMaiz2026,
                PotreroId = IdsSemilla.PotreroEste,
                FechaInicio = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2027, 3, 31, 0, 0, 0, DateTimeKind.Utc),
                Estado = EstadoCampana.Activa
            });

        // Evento y tarea de ejemplo para que la web tenga algo que mostrar.
        await SembrarPorIdAsync(db.Eventos, cancellationToken,
            new Evento
            {
                Id = IdsSemilla.EventoSiembraDemo,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                TipoEventoId = IdsSemilla.TipoEventoSiembra,
                UsuarioId = IdsSemilla.UsuarioIngeniero,
                Fecha = new DateTime(2026, 9, 10, 12, 0, 0, DateTimeKind.Utc),
                Latitud = -34.9011,
                Longitud = -56.1645,
                Descripcion = "Siembra de soja en el Potrero Norte.",
                Ubicacion = "Potrero Norte, La Esperanza",
                Estado = EstadoEvento.Registrado
            });

        await SembrarPorIdAsync(db.Tareas, cancellationToken,
            new Tarea
            {
                Id = IdsSemilla.TareaPulverizacionDemo,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                CampanaPotreroId = IdsSemilla.CampanaPotreroSojaNorte,
                EventoId = IdsSemilla.EventoSiembraDemo,
                TipoTareaId = IdsSemilla.TipoTareaPulverizacion,
                Descripcion = "Pulverización de control de malezas.",
                FechaPlanificada = new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc),
                CreadaPorUsuarioId = IdsSemilla.UsuarioIngeniero,
                Estado = EstadoTarea.Planificada
            });

        await db.SaveChangesAsync(cancellationToken);

        // Repara eventos viejos que se hayan creado sin coordenadas.
        await RepararEventoDemoAsync(db, cancellationToken);
    }

    /// <summary>
    /// Agrega únicamente los registros cuyo identificador fijo todavía no existe.
    /// </summary>
    private static async Task SembrarPorIdAsync<T>(
        DbSet<T> conjunto,
        CancellationToken cancellationToken,
        params T[] entidades)
        where T : EntidadBase
    {
        var ids = entidades.Select(entidad => entidad.Id).ToList();
        var existentes = await conjunto
            .IgnoreQueryFilters()
            .Where(entidad => ids.Contains(entidad.Id))
            .Select(entidad => entidad.Id)
            .ToListAsync(cancellationToken);

        var yaExisten = existentes.ToHashSet();

        foreach (var entidad in entidades)
        {
            if (!yaExisten.Contains(entidad.Id))
            {
                conjunto.Add(entidad);
            }
        }
    }

    /// <summary>
    /// Los alcances usan un identificador aleatorio, por lo que la comprobación se
    /// hace por su clave natural (usuario + empresa + establecimiento).
    /// </summary>
    private static async Task SembrarAlcancesAsync(
        SigaDbContext db,
        CancellationToken cancellationToken)
    {
        var existentes = await db.UsuarioAlcances
            .IgnoreQueryFilters()
            .Select(alcance => new { alcance.UsuarioId, alcance.EmpresaId, alcance.EstablecimientoId })
            .ToListAsync(cancellationToken);

        var alcances = new[]
        {
            new UsuarioAlcance
            {
                UsuarioId = IdsSemilla.UsuarioEmpresa,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            },
            new UsuarioAlcance
            {
                UsuarioId = IdsSemilla.UsuarioIngeniero,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            },
            new UsuarioAlcance
            {
                UsuarioId = IdsSemilla.UsuarioOperario,
                EmpresaId = IdsSemilla.EmpresaAgroSur,
                EstablecimientoId = IdsSemilla.EstablecimientoLaEsperanza
            },
            new UsuarioAlcance
            {
                UsuarioId = IdsSemilla.UsuarioEmpresaNorte,
                EmpresaId = IdsSemilla.EmpresaCampoNorte
            },
            new UsuarioAlcance
            {
                UsuarioId = IdsSemilla.UsuarioContratista,
                EmpresaId = IdsSemilla.EmpresaAgroSur
            }
        };

        foreach (var alcance in alcances)
        {
            var existe = existentes.Any(candidato =>
                candidato.UsuarioId == alcance.UsuarioId &&
                candidato.EmpresaId == alcance.EmpresaId &&
                candidato.EstablecimientoId == alcance.EstablecimientoId);

            if (!existe)
            {
                db.UsuarioAlcances.Add(alcance);
            }
        }
    }

    /// <summary>
    /// Completa las coordenadas del evento demo si una versión anterior lo creó
    /// sin geolocalización, para que el mapa de establecimientos lo muestre.
    /// </summary>
    private static async Task RepararEventoDemoAsync(
        SigaDbContext db,
        CancellationToken cancellationToken)
    {
        var evento = await db.Eventos
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                candidato => candidato.Id == IdsSemilla.EventoSiembraDemo,
                cancellationToken);

        if (evento is null ||
            (evento.Latitud is not null && evento.Longitud is not null))
        {
            return;
        }

        evento.Latitud = -34.9011;
        evento.Longitud = -56.1645;

        await db.SaveChangesAsync(cancellationToken);
    }
}
