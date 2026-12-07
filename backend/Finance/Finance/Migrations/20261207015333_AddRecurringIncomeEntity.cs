using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringIncomeEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecurringIncomeId",
                table: "Incomes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecurringIncomes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    DayOfMonth = table.Column<int>(type: "integer", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    SalaryId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    EndMonth = table.Column<DateOnly>(type: "date", nullable: true),
                    LastGeneratedMonth = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringIncomes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecurringIncomes_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecurringIncomes_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RecurringIncomes_Salaries_SalaryId",
                        column: x => x.SalaryId,
                        principalTable: "Salaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RecurringIncomes_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Incomes_RecurringIncomeId",
                table: "Incomes",
                column: "RecurringIncomeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringIncomes_AccountId",
                table: "RecurringIncomes",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringIncomes_CategoryId",
                table: "RecurringIncomes",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringIncomes_SalaryId",
                table: "RecurringIncomes",
                column: "SalaryId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringIncomes_UserId",
                table: "RecurringIncomes",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Incomes_RecurringIncomes_RecurringIncomeId",
                table: "Incomes",
                column: "RecurringIncomeId",
                principalTable: "RecurringIncomes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Incomes_RecurringIncomes_RecurringIncomeId",
                table: "Incomes");

            migrationBuilder.DropTable(
                name: "RecurringIncomes");

            migrationBuilder.DropIndex(
                name: "IX_Incomes_RecurringIncomeId",
                table: "Incomes");

            migrationBuilder.DropColumn(
                name: "RecurringIncomeId",
                table: "Incomes");
        }
    }
}
