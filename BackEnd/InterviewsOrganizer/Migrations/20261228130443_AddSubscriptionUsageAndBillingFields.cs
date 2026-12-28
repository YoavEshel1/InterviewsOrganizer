using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterviewsOrganizer.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionUsageAndBillingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsQuotaExempt",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MonthlyCompanyQuota",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PlanName",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubscriptionEndUtc",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubscriptionStartUtc",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "UserSubscriptionUsages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PeriodStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PeriodEndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompaniesScanned = table.Column<int>(type: "int", nullable: false),
                    CacheHits = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSubscriptionUsages", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserSubscriptionUsages_UserId_PeriodStartUtc_PeriodEndUtc",
                table: "UserSubscriptionUsages",
                columns: new[] { "UserId", "PeriodStartUtc", "PeriodEndUtc" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSubscriptionUsages");

            migrationBuilder.DropColumn(
                name: "IsQuotaExempt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "MonthlyCompanyQuota",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "PlanName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SubscriptionEndUtc",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SubscriptionStartUtc",
                table: "AspNetUsers");
        }
    }
}
