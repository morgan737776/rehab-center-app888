using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEMKIntegrationAndBrigadeMembers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "AddressLatitude",
                table: "Patients",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "AddressLongitude",
                table: "Patients",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExternalEMKId",
                table: "Patients",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsEMKSynced",
                table: "Patients",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSyncedWithEMK",
                table: "Patients",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AutoSyncWithEMK",
                table: "MobileBrigades",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastEMKSync",
                table: "MobileBrigades",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MobileBrigadeMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MobileBrigadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    StaffId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MobileBrigadeMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MobileBrigadeMembers_MobileBrigades_MobileBrigadeId",
                        column: x => x.MobileBrigadeId,
                        principalTable: "MobileBrigades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MobileBrigadeMembers_Staff_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staff",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MobileBrigadeMembers_MobileBrigadeId",
                table: "MobileBrigadeMembers",
                column: "MobileBrigadeId");

            migrationBuilder.CreateIndex(
                name: "IX_MobileBrigadeMembers_StaffId",
                table: "MobileBrigadeMembers",
                column: "StaffId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MobileBrigadeMembers");

            migrationBuilder.DropColumn(
                name: "AddressLatitude",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "AddressLongitude",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "ExternalEMKId",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "IsEMKSynced",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "LastSyncedWithEMK",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "AutoSyncWithEMK",
                table: "MobileBrigades");

            migrationBuilder.DropColumn(
                name: "LastEMKSync",
                table: "MobileBrigades");
        }
    }
}
