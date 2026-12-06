using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeUserEmails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing emails are lowercased to match the normalization done on register and login
            migrationBuilder.Sql("UPDATE \"Users\" SET \"Email\" = LOWER(TRIM(\"Email\"));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The original casing is lost, so there is nothing to revert
        }
    }
}
