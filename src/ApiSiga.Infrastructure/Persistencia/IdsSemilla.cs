namespace ApiSiga.Infrastructure.Persistencia;

/// <summary>
/// Identificadores estables para que la web y el móvil puedan usar datos demo.
/// Al ser fijos, siempre apuntan al mismo registro aunque se reinicie la base.
/// </summary>
public static class IdsSemilla
{
    // Empresas de ejemplo.
    public static readonly Guid EmpresaAgroSur = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid EmpresaCampoNorte = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // Establecimientos.
    public static readonly Guid EstablecimientoLaEsperanza = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid EstablecimientoElOmbu = Guid.Parse("44444444-4444-4444-4444-444444444444");

    // Potreros.
    public static readonly Guid PotreroNorte = Guid.Parse("55555555-5555-5555-5555-555555555551");
    public static readonly Guid PotreroSur = Guid.Parse("55555555-5555-5555-5555-555555555552");
    public static readonly Guid PotreroEste = Guid.Parse("66666666-6666-6666-6666-666666666661");

    // Cultivos.
    public static readonly Guid CultivoSoja = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid CultivoTrigo = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid CultivoMaiz = Guid.Parse("20000000-0000-0000-0000-000000000001");

    // Tipos de evento.
    public static readonly Guid TipoEventoSiembra = Guid.Parse("e0000000-0000-0000-0000-000000000001");
    public static readonly Guid TipoEventoAplicacion = Guid.Parse("e0000000-0000-0000-0000-000000000002");
    public static readonly Guid TipoEventoCosecha = Guid.Parse("e0000000-0000-0000-0000-000000000003");

    // Tipos de tarea.
    public static readonly Guid TipoTareaPulverizacion = Guid.Parse("f0000000-0000-0000-0000-000000000001");
    public static readonly Guid TipoTareaFertilizacion = Guid.Parse("f0000000-0000-0000-0000-000000000002");
    public static readonly Guid TipoTareaCosecha = Guid.Parse("f0000000-0000-0000-0000-000000000003");

    // Usuarios demo (uno por rol).
    public static readonly Guid UsuarioAdmin = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    public static readonly Guid UsuarioEmpresa = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    public static readonly Guid UsuarioIngeniero = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003");
    public static readonly Guid UsuarioOperario = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000004");
    public static readonly Guid UsuarioEmpresaNorte = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000005");
    public static readonly Guid UsuarioContratista = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000006");

    // Contratista vinculado al usuario contratista.
    public static readonly Guid ContratistaDemo = Guid.Parse("cccccccc-0000-0000-0000-000000000001");

    // Campañas.
    public static readonly Guid CampanaSoja2026 = Guid.Parse("dddddddd-0000-0000-0000-000000000001");
    public static readonly Guid CampanaMaiz2026 = Guid.Parse("dddddddd-0000-0000-0000-000000000002");

    // Asignación de potreros a campañas.
    public static readonly Guid CampanaPotreroSojaNorte = Guid.Parse("dededede-0000-0000-0000-000000000001");
    public static readonly Guid CampanaPotreroSojaSur = Guid.Parse("dededede-0000-0000-0000-000000000002");
    public static readonly Guid CampanaPotreroMaizEste = Guid.Parse("dededede-0000-0000-0000-000000000003");

    // Insumos y maquinaria.
    public static readonly Guid InsumoGlifosato = Guid.Parse("abababab-0000-0000-0000-000000000001");
    public static readonly Guid InsumoUrea = Guid.Parse("abababab-0000-0000-0000-000000000002");

    public static readonly Guid MaquinariaPulverizadora = Guid.Parse("acacacac-0000-0000-0000-000000000001");
    public static readonly Guid MaquinariaTractor = Guid.Parse("acacacac-0000-0000-0000-000000000002");

    // Evento y tarea demo.
    public static readonly Guid EventoSiembraDemo = Guid.Parse("e1000000-0000-0000-0000-000000000001");
    public static readonly Guid TareaPulverizacionDemo = Guid.Parse("f1000000-0000-0000-0000-000000000001");
}
