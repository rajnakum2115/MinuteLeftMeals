using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinuteLeftMeals.Migrations
{
    /// <inheritdoc />
    public partial class AddCatalogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CatalogId",
                table: "Items",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CatalogId",
                table: "Batches",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Catalogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SellerId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Catalogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Catalogs_Sellers_SellerId",
                        column: x => x.SellerId,
                        principalTable: "Sellers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Items_CatalogId",
                table: "Items",
                column: "CatalogId");

            migrationBuilder.CreateIndex(
                name: "IX_Batches_CatalogId",
                table: "Batches",
                column: "CatalogId");

            migrationBuilder.CreateIndex(
                name: "IX_Catalogs_SellerId",
                table: "Catalogs",
                column: "SellerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Batches_Catalogs_CatalogId",
                table: "Batches",
                column: "CatalogId",
                principalTable: "Catalogs",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Items_Catalogs_CatalogId",
                table: "Items",
                column: "CatalogId",
                principalTable: "Catalogs",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Batches_Catalogs_CatalogId",
                table: "Batches");

            migrationBuilder.DropForeignKey(
                name: "FK_Items_Catalogs_CatalogId",
                table: "Items");

            migrationBuilder.DropTable(
                name: "Catalogs");

            migrationBuilder.DropIndex(
                name: "IX_Items_CatalogId",
                table: "Items");

            migrationBuilder.DropIndex(
                name: "IX_Batches_CatalogId",
                table: "Batches");

            migrationBuilder.DropColumn(
                name: "CatalogId",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "CatalogId",
                table: "Batches");
        }
    }
}
