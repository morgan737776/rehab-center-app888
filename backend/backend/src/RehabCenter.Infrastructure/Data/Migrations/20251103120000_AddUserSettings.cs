using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    
                    // Notifications
                    EmailNotifications = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    PushNotifications = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    SmsNotifications = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    NotificationSound = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    NotificationEmailDigest = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    NotificationEmailFrequency = table.Column<string>(type: "text", nullable: false, defaultValue: "daily"),
                    
                    // Regional
                    Language = table.Column<string>(type: "text", nullable: false, defaultValue: "ru"),
                    Theme = table.Column<string>(type: "text", nullable: false, defaultValue: "light"),
                    Timezone = table.Column<string>(type: "text", nullable: false, defaultValue: "Europe/Moscow"),
                    DateFormat = table.Column<string>(type: "text", nullable: false, defaultValue: "dd.MM.yyyy"),
                    TimeFormat = table.Column<string>(type: "text", nullable: false, defaultValue: "24"),
                    
                    // Appearance
                    CompactMode = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Density = table.Column<string>(type: "text", nullable: false, defaultValue: "comfortable"),
                    FontSize = table.Column<string>(type: "text", nullable: false, defaultValue: "medium"),
                    
                    // Security
                    TwoFactorAuth = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    SessionTimeout = table.Column<int>(type: "integer", nullable: false, defaultValue: 30),
                    LoginAlerts = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    PasswordExpiry = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    PasswordExpiryDays = table.Column<int>(type: "integer", nullable: false, defaultValue: 90),
                    
                    // BaseEntity
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserSettings_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserSettings_UserId",
                table: "UserSettings",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSettings");
        }
    }
}






