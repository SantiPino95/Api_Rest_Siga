using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ApiSiga.Infrastructure.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class A2ModulosNuevos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Descripcion",
                table: "Tareas",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnulacion",
                table: "Tareas",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnulacion",
                table: "Eventos",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ubicacion",
                table: "Eventos",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Descripcion",
                table: "Tareas");

            migrationBuilder.DropColumn(
                name: "MotivoAnulacion",
                table: "Tareas");

            migrationBuilder.DropColumn(
                name: "MotivoAnulacion",
                table: "Eventos");

            migrationBuilder.DropColumn(
                name: "Ubicacion",
                table: "Eventos");
        }
    }
}
