using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceResourcesModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Добавляем новые поля в таблицу Services
            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Services",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "Services",
                type: "character varying(7)",
                maxLength: 7,
                nullable: true);

            // Преобразуем Category из string в int (enum)
            // Сначала создаем временную колонку
            migrationBuilder.AddColumn<int>(
                name: "CategoryInt",
                table: "Services",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            // Преобразуем существующие строковые значения в enum
            migrationBuilder.Sql(@"
                UPDATE ""Services""
                SET ""CategoryInt"" = CASE
                    WHEN ""Category"" = 'Консультации' OR ""Category"" = 'Consultation' THEN 1
                    WHEN ""Category"" = 'Процедуры' OR ""Category"" = 'Procedure' THEN 2
                    WHEN ""Category"" = 'Диагностика' OR ""Category"" = 'Diagnostics' THEN 3
                    WHEN ""Category"" = 'Реабилитация' OR ""Category"" = 'Rehab' THEN 4
                    WHEN ""Category"" = 'ЛФК' OR ""Category"" = 'Физиотерапия' OR ""Category"" = 'Массаж' OR ""Category"" = 'Механотерапия' OR ""Category"" = 'Рефлексотерапия' THEN 4
                    ELSE 2
                END
            ");

            // Удаляем старую колонку Category
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Services");

            // Переименовываем CategoryInt в Category
            migrationBuilder.RenameColumn(
                name: "CategoryInt",
                table: "Services",
                newName: "Category");

            // Создаем уникальный индекс для Code
            migrationBuilder.CreateIndex(
                name: "IX_Services_Code",
                table: "Services",
                column: "Code",
                unique: true,
                filter: "\"IsDeleted\" = false");

            // Создаем таблицу ServiceStaffs
            migrationBuilder.CreateTable(
                name: "ServiceStaffs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StaffId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AssignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UnassignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceStaffs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceStaffs_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceStaffs_Staff_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staff",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceStaffs_ServiceId_StaffId",
                table: "ServiceStaffs",
                columns: new[] { "ServiceId", "StaffId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceStaffs_ServiceId",
                table: "ServiceStaffs",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceStaffs_StaffId",
                table: "ServiceStaffs",
                column: "StaffId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceStaffs_IsActive",
                table: "ServiceStaffs",
                column: "IsActive");

            // Создаем таблицу ServiceRooms
            migrationBuilder.CreateTable(
                name: "ServiceRooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AssignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UnassignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceRooms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceRooms_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceRooms_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRooms_ServiceId_RoomId",
                table: "ServiceRooms",
                columns: new[] { "ServiceId", "RoomId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRooms_ServiceId",
                table: "ServiceRooms",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRooms_RoomId",
                table: "ServiceRooms",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceRooms_IsActive",
                table: "ServiceRooms",
                column: "IsActive");

            // Создаем таблицу ServiceEquipments
            migrationBuilder.CreateTable(
                name: "ServiceEquipments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    AssignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UnassignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceEquipments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceEquipments_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ServiceEquipments_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceEquipments_ServiceId_EquipmentId",
                table: "ServiceEquipments",
                columns: new[] { "ServiceId", "EquipmentId" },
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceEquipments_ServiceId",
                table: "ServiceEquipments",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceEquipments_EquipmentId",
                table: "ServiceEquipments",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceEquipments_IsRequired",
                table: "ServiceEquipments",
                column: "IsRequired");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Удаляем таблицы
            migrationBuilder.DropTable(name: "ServiceEquipments");
            migrationBuilder.DropTable(name: "ServiceRooms");
            migrationBuilder.DropTable(name: "ServiceStaffs");

            // Удаляем индекс
            migrationBuilder.DropIndex(
                name: "IX_Services_Code",
                table: "Services");

            // Возвращаем Category обратно в string
            migrationBuilder.AddColumn<string>(
                name: "CategoryString",
                table: "Services",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(@"
                UPDATE ""Services""
                SET ""CategoryString"" = CASE
                    WHEN ""Category"" = 1 THEN 'Consultation'
                    WHEN ""Category"" = 2 THEN 'Procedure'
                    WHEN ""Category"" = 3 THEN 'Diagnostics'
                    WHEN ""Category"" = 4 THEN 'Rehab'
                    ELSE 'Procedure'
                END
            ");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Services");

            migrationBuilder.RenameColumn(
                name: "CategoryString",
                table: "Services",
                newName: "Category");

            // Удаляем новые поля
            migrationBuilder.DropColumn(
                name: "Color",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Services");
        }
    }
}

