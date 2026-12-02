using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ApiSiga.Infrastructure.Persistencia.Migraciones
{
    /// <summary>
    /// Corrige datos creados antes del arreglo de <c>AuditoriaInterceptor</c>:
    /// las filas insertadas con la condición invertida quedaron con
    /// <c>FechaCreacion</c> en el valor por defecto (0001-01-01). También completa
    /// <c>CampanaPotrero.FechaFin</c> con la fecha de fin de su campaña, para que el
    /// control de solapamiento no las trate como asignaciones abiertas.
    /// </summary>
    public partial class BackfillDatosExistentes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Fecha de creación para filas heredadas.
            foreach (var tabla in TablasConFechaCreacion)
            {
                migrationBuilder.Sql(
                    $"""
                    UPDATE [{tabla}]
                    SET [FechaCreacion] = SYSUTCDATETIME()
                    WHERE [FechaCreacion] = '0001-01-01T00:00:00';
                    """);
            }

            // Las asignaciones de campaña sin fin heredan el fin de la campaña.
            // Si la campaña tampoco tiene fecha de fin, se dejan abiertas.
            migrationBuilder.Sql(
                """
                UPDATE cp
                SET cp.[FechaFin] = c.[FechaFin]
                FROM [CampanaPotreros] AS cp
                INNER JOIN [Campanas] AS c ON c.[Id] = cp.[CampanaId]
                WHERE cp.[FechaFin] IS NULL
                  AND c.[FechaFin] IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Una corrección de datos no se revierte: no hay forma de distinguir las
            // filas que tenían el valor por defecto de las que se corrigieron después.
        }

        private static readonly string[] TablasConFechaCreacion =
        [
            "Empresas",
            "Cultivos",
            "Establecimientos",
            "Insumos",
            "Maquinarias",
            "TiposEvento",
            "TiposTarea",
            "Usuarios",
            "Campanas",
            "Potreros",
            "Contratistas",
            "UsuarioAlcances",
            "CampanaPotreros",
            "Eventos",
            "Fotografias",
            "Tareas",
            "TareaInsumos",
            "TareaMaquinarias"
        ];
    }
}
