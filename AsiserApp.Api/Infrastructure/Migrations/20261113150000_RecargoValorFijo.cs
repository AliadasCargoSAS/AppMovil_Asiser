using AsiserApp.Api.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsiserApp.Api.Infrastructure.Migrations
{
    // Nocturno, dominical y festivo pasan a valor fijo por servicio: el porcentaje se reemplaza por el valor por auxiliar.
    [DbContext(typeof(AppDbContext))]
    [Migration("20261113150000_RecargoValorFijo")]
    public partial class RecargoValorFijo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RecargoPorcentaje", table: "Servicios");

            migrationBuilder.AddColumn<decimal>(
                name: "RecargoValor",
                table: "Servicios",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RecargoValor", table: "Servicios");

            migrationBuilder.AddColumn<decimal>(
                name: "RecargoPorcentaje",
                table: "Servicios",
                type: "decimal(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);
        }
    }
}
