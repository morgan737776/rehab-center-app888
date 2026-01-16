using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignedMobileBrigadeIdToRehabilitationCourses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Добавляем колонку только если её нет
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 
                        FROM information_schema.columns 
                        WHERE table_name = 'RehabilitationCourses' 
                        AND column_name = 'AssignedMobileBrigadeId'
                    ) THEN
                        ALTER TABLE ""RehabilitationCourses""
                        ADD COLUMN ""AssignedMobileBrigadeId"" uuid NULL;
                    END IF;
                END $$;
            ");

            // Создаем индекс только если его ещё нет
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 
                        FROM pg_indexes 
                        WHERE tablename = 'RehabilitationCourses' 
                        AND indexname = 'IX_RehabilitationCourses_AssignedMobileBrigadeId'
                    ) THEN
                        CREATE INDEX ""IX_RehabilitationCourses_AssignedMobileBrigadeId""
                        ON ""RehabilitationCourses"" (""AssignedMobileBrigadeId"");
                    END IF;
                END $$;
            ");

            // Добавляем внешний ключ только если его нет
            migrationBuilder.Sql(@"
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1 
                        FROM information_schema.table_constraints 
                        WHERE constraint_name = 'FK_RehabilitationCourses_MobileBrigades_AssignedMobileBrigadeId'
                    ) THEN
                        ALTER TABLE ""RehabilitationCourses""
                        ADD CONSTRAINT ""FK_RehabilitationCourses_MobileBrigades_AssignedMobileBrigadeId""
                        FOREIGN KEY (""AssignedMobileBrigadeId"")
                        REFERENCES ""MobileBrigades"" (""Id"")
                        ON DELETE SET NULL;
                    END IF;
                END $$;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RehabilitationCourses_MobileBrigades_AssignedMobileBrigadeId",
                table: "RehabilitationCourses");

            migrationBuilder.DropIndex(
                name: "IX_RehabilitationCourses_AssignedMobileBrigadeId",
                table: "RehabilitationCourses");

            migrationBuilder.DropColumn(
                name: "AssignedMobileBrigadeId",
                table: "RehabilitationCourses");
        }
    }
}

