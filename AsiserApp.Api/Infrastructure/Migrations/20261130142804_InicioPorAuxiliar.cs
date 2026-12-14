using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsiserApp.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InicioPorAuxiliar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InicioReal",
                table: "ServicioAuxiliares",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InicioReal",
                table: "ServicioAuxiliares");
        }
    }
}
