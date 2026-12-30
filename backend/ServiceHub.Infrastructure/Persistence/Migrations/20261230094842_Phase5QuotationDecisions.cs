using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5QuotationDecisions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Quotations_Status",
                table: "Quotations");

            migrationBuilder.AddColumn<decimal>(
                name: "AgreedAmount",
                table: "Quotations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DecidedAt",
                table: "Quotations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DecidedByUserId",
                table: "Quotations",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InspectionCreditAmount",
                table: "Quotations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InspectionPayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QuotationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CustomerMarkedPaidAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CustomerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConfirmedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionPayments", x => x.Id);
                    table.CheckConstraint("CK_InspectionPayments_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_InspectionPayments_Reason", "[Reason] IN ('DecideLater','Rejected')");
                    table.CheckConstraint("CK_InspectionPayments_Status", "[Status] IN ('Due','AwaitingConfirmation','Paid')");
                    table.ForeignKey(
                        name: "FK_InspectionPayments_AspNetUsers_ConfirmedByUserId",
                        column: x => x.ConfirmedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionPayments_AspNetUsers_CustomerUserId",
                        column: x => x.CustomerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InspectionPayments_Quotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "Quotations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Quotations_DecidedByUserId",
                table: "Quotations",
                column: "DecidedByUserId");

            migrationBuilder.CreateIndex(
                name: "UX_Quotations_AcceptedPerRequest",
                table: "Quotations",
                column: "ServiceRequestId",
                unique: true,
                filter: "[Status] = 'Accepted'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Quotations_Status",
                table: "Quotations",
                sql: "[Status] IN ('Submitted','Accepted','Expired','Cancelled','Rejected')");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPayments_ConfirmedByUserId",
                table: "InspectionPayments",
                column: "ConfirmedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPayments_CustomerUserId",
                table: "InspectionPayments",
                column: "CustomerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionPayments_QuotationId",
                table: "InspectionPayments",
                column: "QuotationId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Quotations_AspNetUsers_DecidedByUserId",
                table: "Quotations",
                column: "DecidedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Quotations_AspNetUsers_DecidedByUserId",
                table: "Quotations");

            migrationBuilder.DropTable(
                name: "InspectionPayments");

            migrationBuilder.DropIndex(
                name: "IX_Quotations_DecidedByUserId",
                table: "Quotations");

            migrationBuilder.DropIndex(
                name: "UX_Quotations_AcceptedPerRequest",
                table: "Quotations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Quotations_Status",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "AgreedAmount",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "DecidedAt",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "DecidedByUserId",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "InspectionCreditAmount",
                table: "Quotations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Quotations_Status",
                table: "Quotations",
                sql: "[Status] IN ('Submitted','Expired','Cancelled','Rejected')");
        }
    }
}
