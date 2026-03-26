using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinuteLeftMeals.Migrations
{
    /// <inheritdoc />
    public partial class RemoveBuyerAddressFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AddressLine1",
                table: "Buyers");

            migrationBuilder.DropColumn(
                name: "AddressLine2",
                table: "Buyers");

            migrationBuilder.DropColumn(
                name: "City",
                table: "Buyers");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "Buyers");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "Buyers");

            migrationBuilder.DropColumn(
                name: "State",
                table: "Buyers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AddressLine1",
                table: "Buyers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressLine2",
                table: "Buyers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Buyers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "Buyers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "Buyers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "State",
                table: "Buyers",
                type: "TEXT",
                nullable: true);
        }
    }
}
