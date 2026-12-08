using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LittleCheeseWorks.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RobotConectadoIA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClaveHash",
                table: "Robots",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClavePista",
                table: "Robots",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UltimaConexion",
                table: "Robots",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EsDemo",
                table: "Entregas",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AnalisisIA",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UsuarioId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Modelo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Dias = table.Column<int>(type: "integer", nullable: false),
                    Global = table.Column<bool>(type: "boolean", nullable: false),
                    MetricasJson = table.Column<string>(type: "jsonb", nullable: false),
                    ResultadoJson = table.Column<string>(type: "jsonb", nullable: false),
                    TokensEntrada = table.Column<int>(type: "integer", nullable: false),
                    TokensSalida = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnalisisIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnalisisIA_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Telemetrias",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RobotId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    X = table.Column<double>(type: "double precision", nullable: false),
                    Y = table.Column<double>(type: "double precision", nullable: false),
                    Rumbo = table.Column<double>(type: "double precision", nullable: false),
                    Bateria = table.Column<int>(type: "integer", nullable: true),
                    DistanciaCm = table.Column<double>(type: "double precision", nullable: true),
                    ConCarga = table.Column<bool>(type: "boolean", nullable: false),
                    Obstaculo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Telemetrias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Telemetrias_Robots_RobotId",
                        column: x => x.RobotId,
                        principalTable: "Robots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Robots",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "ClaveHash", "ClavePista", "UltimaConexion" },
                values: new object[] { null, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_AnalisisIA_UsuarioId_Fecha",
                table: "AnalisisIA",
                columns: new[] { "UsuarioId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Telemetrias_RobotId_Fecha",
                table: "Telemetrias",
                columns: new[] { "RobotId", "Fecha" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnalisisIA");

            migrationBuilder.DropTable(
                name: "Telemetrias");

            migrationBuilder.DropColumn(
                name: "ClaveHash",
                table: "Robots");

            migrationBuilder.DropColumn(
                name: "ClavePista",
                table: "Robots");

            migrationBuilder.DropColumn(
                name: "UltimaConexion",
                table: "Robots");

            migrationBuilder.DropColumn(
                name: "EsDemo",
                table: "Entregas");
        }
    }
}
