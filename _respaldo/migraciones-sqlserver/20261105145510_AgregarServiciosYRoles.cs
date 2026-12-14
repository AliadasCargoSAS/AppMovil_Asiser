using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AsiserApp.Api.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarServiciosYRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Rol",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 3);

            // Los usuarios existentes quedan como auxiliares; el más antiguo administra la app.
            migrationBuilder.Sql("UPDATE Usuarios SET Rol = 1 WHERE Id = (SELECT MIN(Id) FROM Usuarios)");

            migrationBuilder.CreateTable(
                name: "Catalogos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Catalogos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Servicios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    CiudadId = table.Column<int>(type: "int", nullable: false),
                    TipoDocumentoId = table.Column<int>(type: "int", nullable: false),
                    Remesa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    InicioProgramado = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FinProgramado = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    InicioReal = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FinReal = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Actividades = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Comentarios = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    GeneraRecargo = table.Column<bool>(type: "bit", nullable: true),
                    TipoRecargoId = table.Column<int>(type: "int", nullable: true),
                    CreadoPorId = table.Column<int>(type: "int", nullable: false),
                    CreadoEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Servicios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Servicios_Catalogos_CiudadId",
                        column: x => x.CiudadId,
                        principalTable: "Catalogos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Servicios_Catalogos_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Catalogos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Servicios_Catalogos_TipoDocumentoId",
                        column: x => x.TipoDocumentoId,
                        principalTable: "Catalogos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Servicios_Catalogos_TipoRecargoId",
                        column: x => x.TipoRecargoId,
                        principalTable: "Catalogos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Servicios_Usuarios_CreadoPorId",
                        column: x => x.CreadoPorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServicioAuxiliares",
                columns: table => new
                {
                    ServicioId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicioAuxiliares", x => new { x.ServicioId, x.UsuarioId });
                    table.ForeignKey(
                        name: "FK_ServicioAuxiliares_Servicios_ServicioId",
                        column: x => x.ServicioId,
                        principalTable: "Servicios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServicioAuxiliares_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServicioEventos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServicioId = table.Column<int>(type: "int", nullable: false),
                    Etapa = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Latitud = table.Column<double>(type: "float", nullable: true),
                    Longitud = table.Column<double>(type: "float", nullable: true),
                    Nota = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicioEventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServicioEventos_Servicios_ServicioId",
                        column: x => x.ServicioId,
                        principalTable: "Servicios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServicioEventos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServicioFotos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServicioId = table.Column<int>(type: "int", nullable: false),
                    Archivo = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    TipoContenido = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    SubidaPorId = table.Column<int>(type: "int", nullable: false),
                    SubidaEn = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicioFotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServicioFotos_Servicios_ServicioId",
                        column: x => x.ServicioId,
                        principalTable: "Servicios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Catalogos",
                columns: new[] { "Id", "Activo", "Nombre", "Tipo" },
                values: new object[,]
                {
                    { 1, true, "Cliente de prueba 1", 1 },
                    { 2, true, "Cliente de prueba 2", 1 },
                    { 3, true, "Barranquilla", 2 },
                    { 4, true, "Bogotá", 2 },
                    { 5, true, "Bucaramanga", 2 },
                    { 6, true, "Buenaventura", 2 },
                    { 7, true, "Cali", 2 },
                    { 8, true, "Cartagena", 2 },
                    { 9, true, "Medellín", 2 },
                    { 10, true, "Remesa", 3 },
                    { 11, true, "Manifiesto", 3 },
                    { 12, true, "Orden de servicio", 3 },
                    { 13, true, "Nocturno", 4 },
                    { 14, true, "Dominical", 4 },
                    { 15, true, "Festivo", 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Catalogos_Tipo_Nombre",
                table: "Catalogos",
                columns: new[] { "Tipo", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServicioAuxiliares_UsuarioId",
                table: "ServicioAuxiliares",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ServicioEventos_ServicioId",
                table: "ServicioEventos",
                column: "ServicioId");

            migrationBuilder.CreateIndex(
                name: "IX_ServicioEventos_UsuarioId",
                table: "ServicioEventos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ServicioFotos_ServicioId",
                table: "ServicioFotos",
                column: "ServicioId");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_CiudadId",
                table: "Servicios",
                column: "CiudadId");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_ClienteId",
                table: "Servicios",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_CreadoPorId",
                table: "Servicios",
                column: "CreadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_Estado",
                table: "Servicios",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_InicioProgramado",
                table: "Servicios",
                column: "InicioProgramado");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_TipoDocumentoId",
                table: "Servicios",
                column: "TipoDocumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_Servicios_TipoRecargoId",
                table: "Servicios",
                column: "TipoRecargoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServicioAuxiliares");

            migrationBuilder.DropTable(
                name: "ServicioEventos");

            migrationBuilder.DropTable(
                name: "ServicioFotos");

            migrationBuilder.DropTable(
                name: "Servicios");

            migrationBuilder.DropTable(
                name: "Catalogos");

            migrationBuilder.DropColumn(
                name: "Rol",
                table: "Usuarios");
        }
    }
}
