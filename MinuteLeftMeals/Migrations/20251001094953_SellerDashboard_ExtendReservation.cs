using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinuteLeftMeals.Migrations
{
    /// <inheritdoc />
    public partial class SellerDashboard_ExtendReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentMode",
                table: "Reservations",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "ReadyForPickup",
                table: "Reservations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaymentMode",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "ReadyForPickup",
                table: "Reservations");
        }
    }
}
