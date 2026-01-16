using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFeatureFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeatureFlags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Type = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Configuration = table.Column<string>(type: "text", nullable: true),
                    Priority = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Percentage = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeatureFlags", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeatureFlags_Name",
                table: "FeatureFlags",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeatureFlags_IsEnabled_Type",
                table: "FeatureFlags",
                columns: new[] { "IsEnabled", "Type" });

            // Инициализация базовых Feature Flags
            migrationBuilder.InsertData(
                table: "FeatureFlags",
                columns: new[] { "Id", "Name", "Description", "IsEnabled", "Type", "Priority", "CreatedAt", "IsDeleted" },
                values: new object[,]
                {
                    { Guid.NewGuid(), "MobileRehabEnabled", "Мобильная реабилитация", false, 0, 0, DateTime.UtcNow, false },
                    { Guid.NewGuid(), "TelemedicineEnabled", "Телемедицина", false, 0, 0, DateTime.UtcNow, false },
                    { Guid.NewGuid(), "AIPredictionsEnabled", "AI прогнозирование рисков", false, 0, 0, DateTime.UtcNow, false },
                    { Guid.NewGuid(), "NewDashboardEnabled", "Новый дизайн Dashboard", false, 0, 0, DateTime.UtcNow, false }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeatureFlags");
        }
    }
}


