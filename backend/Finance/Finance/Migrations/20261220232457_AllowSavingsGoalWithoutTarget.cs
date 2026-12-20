using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Migrations
{
    /// <inheritdoc />
    public partial class AllowSavingsGoalWithoutTarget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "TargetAmount",
                table: "SavingsGoals",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint(
                name: "CK_SavingsGoals_TargetDate",
                table: "SavingsGoals",
                sql: "\"TargetDate\" IS NULL OR \"TargetAmount\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_SavingsGoals_TargetDate",
                table: "SavingsGoals");

            // Cofrinhos without a goal can't go back to a required target: they stop being cofrinhos (the accounts
            // and their money stay)
            migrationBuilder.Sql("DELETE FROM \"SavingsGoals\" WHERE \"TargetAmount\" IS NULL;");

            migrationBuilder.AlterColumn<decimal>(
                name: "TargetAmount",
                table: "SavingsGoals",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);
        }
    }
}
