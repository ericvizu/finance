using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Migrations
{
    /// <inheritdoc />
    public partial class AddRefundLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RefundOfExpenseId",
                table: "Incomes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Incomes_RefundOfExpenseId",
                table: "Incomes",
                column: "RefundOfExpenseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Incomes_Expenses_RefundOfExpenseId",
                table: "Incomes",
                column: "RefundOfExpenseId",
                principalTable: "Expenses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Incomes_Expenses_RefundOfExpenseId",
                table: "Incomes");

            migrationBuilder.DropIndex(
                name: "IX_Incomes_RefundOfExpenseId",
                table: "Incomes");

            migrationBuilder.DropColumn(
                name: "RefundOfExpenseId",
                table: "Incomes");
        }
    }
}
