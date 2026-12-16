using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyLittleRPG.Api.Migrations
{
    /// <inheritdoc />
    public partial class AjoutInstanceMonstre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DomicileX",
                table: "Personnages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DomicileY",
                table: "Personnages",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InstancesMonstres",
                columns: table => new
                {
                    PositionX = table.Column<int>(type: "int", nullable: false),
                    PositionY = table.Column<int>(type: "int", nullable: false),
                    MonstreId = table.Column<int>(type: "int", nullable: false),
                    Niveau = table.Column<int>(type: "int", nullable: false),
                    PointsVieMax = table.Column<int>(type: "int", nullable: false),
                    PointsVieActuels = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstancesMonstres", x => new { x.PositionX, x.PositionY });
                    table.ForeignKey(
                        name: "FK_InstancesMonstres_Pokemons_MonstreId",
                        column: x => x.MonstreId,
                        principalTable: "Pokemons",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InstancesMonstres_Tuiles_PositionX_PositionY",
                        columns: x => new { x.PositionX, x.PositionY },
                        principalTable: "Tuiles",
                        principalColumns: new[] { "PositionX", "PositionY" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_InstancesMonstres_MonstreId",
                table: "InstancesMonstres",
                column: "MonstreId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstancesMonstres");

            migrationBuilder.DropColumn(
                name: "DomicileX",
                table: "Personnages");

            migrationBuilder.DropColumn(
                name: "DomicileY",
                table: "Personnages");
        }
    }
}
