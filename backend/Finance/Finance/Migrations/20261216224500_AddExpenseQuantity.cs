using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "Expenses",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "ExpenseItems",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Expenses_Quantity",
                table: "Expenses",
                sql: "\"Quantity\" BETWEEN 1 AND 999");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ExpenseItems_Quantity",
                table: "ExpenseItems",
                sql: "\"Quantity\" BETWEEN 1 AND 999");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Expenses_Quantity",
                table: "Expenses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ExpenseItems_Quantity",
                table: "ExpenseItems");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "Expenses");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "ExpenseItems");
        }
    }
}
