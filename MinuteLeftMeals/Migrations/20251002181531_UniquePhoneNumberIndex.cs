using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MinuteLeftMeals.Migrations
{
    /// <inheritdoc />
    public partial class UniquePhoneNumberIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop any previous index if it exists (SQLite tolerant drop)
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_AspNetUsers_PhoneNumber\";");

            // Clean up duplicates by nulling PhoneNumber for non-primary duplicates
            // Keep the lexicographically smallest Id per PhoneNumber, null others
            migrationBuilder.Sql(@"
WITH dupes AS (
    SELECT PhoneNumber
    FROM AspNetUsers
    WHERE PhoneNumber IS NOT NULL
    GROUP BY PhoneNumber
    HAVING COUNT(*) > 1
), keepers AS (
    SELECT MIN(Id) AS Id, PhoneNumber
    FROM AspNetUsers
    WHERE PhoneNumber IN (SELECT PhoneNumber FROM dupes)
    GROUP BY PhoneNumber
)
UPDATE AspNetUsers
SET PhoneNumber = NULL
WHERE PhoneNumber IN (SELECT PhoneNumber FROM dupes)
  AND Id NOT IN (SELECT Id FROM keepers);
");

            // Create a filtered unique index so NULLs are allowed
            migrationBuilder.Sql("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_AspNetUsers_PhoneNumber\" ON \"AspNetUsers\" (\"PhoneNumber\") WHERE PhoneNumber IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_AspNetUsers_PhoneNumber\";");
        }
    }
}
