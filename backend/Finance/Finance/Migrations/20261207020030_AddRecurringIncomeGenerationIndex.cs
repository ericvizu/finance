using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringIncomeGenerationIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Incomes_RecurringIncomeId",
                table: "Incomes");

            migrationBuilder.CreateIndex(
                name: "IX_Incomes_RecurringIncomeId_Date",
                table: "Incomes",
                columns: new[] { "RecurringIncomeId", "Date" },
                unique: true,
                filter: "\"RecurringIncomeId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Incomes_RecurringIncomeId_Date",
                table: "Incomes");

            migrationBuilder.CreateIndex(
                name: "IX_Incomes_RecurringIncomeId",
                table: "Incomes",
                column: "RecurringIncomeId");
        }
    }
}
