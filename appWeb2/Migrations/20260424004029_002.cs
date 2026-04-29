using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace appWeb2.Migrations
{
    /// <inheritdoc />
    public partial class _002 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "VideoJuegosId",
                table: "detalle_compra",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_detalle_compra_VideoJuegosId",
                table: "detalle_compra",
                column: "VideoJuegosId");

            migrationBuilder.AddForeignKey(
                name: "FK_detalle_compra_Videojuegos_VideoJuegosId",
                table: "detalle_compra",
                column: "VideoJuegosId",
                principalTable: "Videojuegos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_detalle_compra_Videojuegos_VideoJuegosId",
                table: "detalle_compra");

            migrationBuilder.DropIndex(
                name: "IX_detalle_compra_VideoJuegosId",
                table: "detalle_compra");

            migrationBuilder.AlterColumn<string>(
                name: "VideoJuegosId",
                table: "detalle_compra",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");
        }
    }
}
