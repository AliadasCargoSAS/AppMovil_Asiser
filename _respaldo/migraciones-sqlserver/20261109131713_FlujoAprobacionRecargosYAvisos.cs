using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AsiserApp.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FlujoAprobacionRecargosYAvisos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Servicios_Catalogos_TipoRecargoId",
                table: "Servicios");

            migrationBuilder.DropIndex(
                name: "IX_Servicios_TipoRecargoId",
                table: "Servicios");

            migrationBuilder.RenameColumn(
                name: "TipoRecargoId",
                table: "Servicios",
                newName: "RecargoClase");

            migrationBuilder.RenameColumn(
                name: "Remesa",
                table: "Servicios",
                newName: "OrdenServicio");

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaIngreso",
                table: "Usuarios",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Salario",
                table: "Usuarios",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SedeId",
                table: "Usuarios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AuxiliaresRequeridos",
                table: "Servicios",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "RecargoHoras",
                table: "Servicios",
                type: "decimal(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RecargoPorcentaje",
                table: "Servicios",
                type: "decimal(6,2)",
                precision: 6,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RecargoValor",
                table: "ServicioAuxiliares",
                type: "decimal(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nit",
                table: "Catalogos",
                type: "varchar(20)",
                unicode: false,
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Notificaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    ServicioId = table.Column<int>(type: "int", nullable: true),
                    Titulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Leida = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notificaciones_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ServicioTransportes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServicioId = table.Column<int>(type: "int", nullable: false),
                    Medio = table.Column<int>(type: "int", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(14,2)", precision: 14, scale: 2, nullable: false),
                    Archivo = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    TipoContenido = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicioTransportes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServicioTransportes_Servicios_ServicioId",
                        column: x => x.ServicioId,
                        principalTable: "Servicios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServicioTransportes_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 1,
                column: "Nit",
                value: "900000001-1");

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 2,
                column: "Nit",
                value: "900000002-2");

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 3,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 4,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 5,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 6,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 7,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 8,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 9,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 10,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 11,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 12,
                column: "Nit",
                value: null);

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Nit", "Nombre", "Tipo" },
                values: new object[] { null, "Bogotá", 5 });

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Nit", "Nombre", "Tipo" },
                values: new object[] { null, "Barranquilla", 5 });

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Nit", "Nombre", "Tipo" },
                values: new object[] { null, "Buenaventura", 5 });

            migrationBuilder.InsertData(
                table: "Catalogos",
                columns: new[] { "Id", "Activo", "Nit", "Nombre", "Tipo" },
                values: new object[] { 16, true, null, "Cartagena", 5 });

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_SedeId",
                table: "Usuarios",
                column: "SedeId");

            migrationBuilder.CreateIndex(
                name: "IX_Catalogos_Tipo_Nit",
                table: "Catalogos",
                columns: new[] { "Tipo", "Nit" },
                unique: true,
                filter: "[Nit] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_UsuarioId_Leida_Fecha",
                table: "Notificaciones",
                columns: new[] { "UsuarioId", "Leida", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_ServicioTransportes_ServicioId",
                table: "ServicioTransportes",
                column: "ServicioId");

            migrationBuilder.CreateIndex(
                name: "IX_ServicioTransportes_UsuarioId",
                table: "ServicioTransportes",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Catalogos_SedeId",
                table: "Usuarios",
                column: "SedeId",
                principalTable: "Catalogos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Catalogos_SedeId",
                table: "Usuarios");

            migrationBuilder.DropTable(
                name: "Notificaciones");

            migrationBuilder.DropTable(
                name: "ServicioTransportes");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_SedeId",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Catalogos_Tipo_Nit",
                table: "Catalogos");

            migrationBuilder.DeleteData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DropColumn(
                name: "FechaIngreso",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "Salario",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "SedeId",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "AuxiliaresRequeridos",
                table: "Servicios");

            migrationBuilder.DropColumn(
                name: "RecargoHoras",
                table: "Servicios");

            migrationBuilder.DropColumn(
                name: "RecargoPorcentaje",
                table: "Servicios");

            migrationBuilder.DropColumn(
                name: "RecargoValor",
                table: "ServicioAuxiliares");

            migrationBuilder.DropColumn(
                name: "Nit",
                table: "Catalogos");

            migrationBuilder.RenameColumn(
                name: "RecargoClase",
                table: "Servicios",
                newName: "TipoRecargoId");

            migrationBuilder.RenameColumn(
                name: "OrdenServicio",
                table: "Servicios",
                newName: "Remesa");

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Nombre", "Tipo" },
                values: new object[] { "Nocturno", 4 });

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Nombre", "Tipo" },
                values: new object[] { "Dominical", 4 });

            migrationBuilder.UpdateData(
                table: "Catalogos",
                keyColumn: "Id",
                keyValue: 15,
                columns: new[] { "Nombre", "Tipo" },
                values: new object[] { "Festivo", 4 });

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_TipoRecargoId",
                table: "Servicios",
                column: "TipoRecargoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Servicios_Catalogos_TipoRecargoId",
                table: "Servicios",
                column: "TipoRecargoId",
                principalTable: "Catalogos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
