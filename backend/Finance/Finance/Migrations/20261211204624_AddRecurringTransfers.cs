using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finance.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecurringTransferId",
                table: "Transfers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecurringTransfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    RecurringIncomeId = table.Column<Guid>(type: "uuid", nullable: true),
                    DayOfMonth = table.Column<int>(type: "integer", nullable: false),
                    FromAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    EndMonth = table.Column<DateOnly>(type: "date", nullable: true),
                    LastGeneratedMonth = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringTransfers", x => x.Id);
                    table.CheckConstraint("CK_RecurringTransfers_Accounts", "\"FromAccountId\" <> \"ToAccountId\"");
                    table.CheckConstraint("CK_RecurringTransfers_Amount", "\"Amount\" IS NULL OR \"Amount\" > 0");
                    table.CheckConstraint("CK_RecurringTransfers_AmountSource", "(\"Amount\" IS NULL) <> (\"RecurringIncomeId\" IS NULL)");
                    table.CheckConstraint("CK_RecurringTransfers_DayOfMonth", "\"DayOfMonth\" BETWEEN 1 AND 31");
                    table.ForeignKey(
                        name: "FK_RecurringTransfers_Accounts_FromAccountId",
                        column: x => x.FromAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecurringTransfers_Accounts_ToAccountId",
                        column: x => x.ToAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecurringTransfers_RecurringIncomes_RecurringIncomeId",
                        column: x => x.RecurringIncomeId,
                        principalTable: "RecurringIncomes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecurringTransfers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Transfers_RecurringTransferId_Date",
                table: "Transfers",
                columns: new[] { "RecurringTransferId", "Date" },
                unique: true,
                filter: "\"RecurringTransferId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransfers_FromAccountId",
                table: "RecurringTransfers",
                column: "FromAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransfers_RecurringIncomeId",
                table: "RecurringTransfers",
                column: "RecurringIncomeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransfers_ToAccountId",
                table: "RecurringTransfers",
                column: "ToAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransfers_UserId",
                table: "RecurringTransfers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Transfers_RecurringTransfers_RecurringTransferId",
                table: "Transfers",
                column: "RecurringTransferId",
                principalTable: "RecurringTransfers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transfers_RecurringTransfers_RecurringTransferId",
                table: "Transfers");

            migrationBuilder.DropTable(
                name: "RecurringTransfers");

            migrationBuilder.DropIndex(
                name: "IX_Transfers_RecurringTransferId_Date",
                table: "Transfers");

            migrationBuilder.DropColumn(
                name: "RecurringTransferId",
                table: "Transfers");
        }
    }
}
