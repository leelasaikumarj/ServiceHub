using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceHub.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5InspectionFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "InspectionFeeSnapshot",
                table: "Quotations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "InspectionIsPaid",
                table: "Quotations",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InspectionFee",
                table: "ProfessionalServices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Quotations_InspectionFee",
                table: "Quotations",
                sql: "([InspectionIsPaid] IS NULL AND [InspectionFeeSnapshot] IS NULL) OR ([InspectionIsPaid] IS NOT NULL AND [InspectionFeeSnapshot] IS NOT NULL AND (([InspectionIsPaid] = 0 AND [InspectionFeeSnapshot] = 0) OR ([InspectionIsPaid] = 1 AND [InspectionFeeSnapshot] >= 0)))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProfessionalServices_InspectionFee",
                table: "ProfessionalServices",
                sql: "[InspectionFee] IS NULL OR [InspectionFee] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Quotations_InspectionFee",
                table: "Quotations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProfessionalServices_InspectionFee",
                table: "ProfessionalServices");

            migrationBuilder.DropColumn(
                name: "InspectionFeeSnapshot",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "InspectionIsPaid",
                table: "Quotations");

            migrationBuilder.DropColumn(
                name: "InspectionFee",
                table: "ProfessionalServices");
        }
    }
}
