using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsiserApp.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecargoPorPersona : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RecargoClase",
                table: "ServicioAuxiliares",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RecargoHoras",
                table: "ServicioAuxiliares",
                type: "decimal(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            // Los servicios ya cerrados conservan el recargo que tenían: se copia a cada persona.
            migrationBuilder.Sql(
                "UPDATE ServicioAuxiliares sa JOIN Servicios s ON s.Id = sa.ServicioId " +
                "SET sa.RecargoClase = s.RecargoClase, sa.RecargoHoras = s.RecargoHoras " +
                "WHERE s.RecargoClase IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecargoClase",
                table: "ServicioAuxiliares");

            migrationBuilder.DropColumn(
                name: "RecargoHoras",
                table: "ServicioAuxiliares");
        }
    }
}
