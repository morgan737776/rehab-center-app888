using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RehabCenter.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMobileRehabilitationModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BedOccupancies_Beds_BedId",
                table: "BedOccupancies");

            migrationBuilder.DropForeignKey(
                name: "FK_BedOccupancies_Patients_PatientId",
                table: "BedOccupancies");

            migrationBuilder.AddColumn<double>(
                name: "CurrentLatitude",
                table: "MobileBrigades",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CurrentLongitude",
                table: "MobileBrigades",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "GPSTrackingEnabled",
                table: "MobileBrigades",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastLocationUpdate",
                table: "MobileBrigades",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TrackingIntervalSeconds",
                table: "MobileBrigades",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "VehicleType",
                table: "MobileBrigades",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BedQueueRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    RequestedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RequestedWardId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AssignedBedId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BedQueueRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BedQueueRequests_Beds_AssignedBedId",
                        column: x => x.AssignedBedId,
                        principalTable: "Beds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_BedQueueRequests_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BedQueueRequests_Wards_RequestedWardId",
                        column: x => x.RequestedWardId,
                        principalTable: "Wards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "MobileVisits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MobileBrigadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    AppointmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScheduledDateTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActualStartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ActualEndTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: false),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    RouteJson = table.Column<string>(type: "text", nullable: true),
                    DistanceKm = table.Column<double>(type: "double precision", nullable: true),
                    EstimatedDurationMinutes = table.Column<int>(type: "integer", nullable: true),
                    ActualDurationMinutes = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CancellationReason = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MobileVisits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MobileVisits_Appointments_AppointmentId",
                        column: x => x.AppointmentId,
                        principalTable: "Appointments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MobileVisits_MobileBrigades_MobileBrigadeId",
                        column: x => x.MobileBrigadeId,
                        principalTable: "MobileBrigades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MobileVisits_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RouteOptimizations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MobileBrigadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    OptimizationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ScheduledDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VisitIdsJson = table.Column<string>(type: "text", nullable: false),
                    OptimizedRouteJson = table.Column<string>(type: "text", nullable: false),
                    TotalDistanceKm = table.Column<double>(type: "double precision", nullable: false),
                    TotalDurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    EstimatedCost = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    AlgorithmUsed = table.Column<string>(type: "text", nullable: true),
                    EfficiencyScore = table.Column<double>(type: "double precision", nullable: true),
                    VisitsCount = table.Column<int>(type: "integer", nullable: false),
                    OptimizedVisitsCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RouteOptimizations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RouteOptimizations_MobileBrigades_MobileBrigadeId",
                        column: x => x.MobileBrigadeId,
                        principalTable: "MobileBrigades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GPSTrackingPoints",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MobileBrigadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    VisitId = table.Column<Guid>(type: "uuid", nullable: true),
                    Latitude = table.Column<double>(type: "double precision", nullable: false),
                    Longitude = table.Column<double>(type: "double precision", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SpeedKmh = table.Column<double>(type: "double precision", nullable: true),
                    AccuracyMeters = table.Column<double>(type: "double precision", nullable: true),
                    AltitudeMeters = table.Column<double>(type: "double precision", nullable: true),
                    Heading = table.Column<double>(type: "double precision", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GPSTrackingPoints", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GPSTrackingPoints_MobileBrigades_MobileBrigadeId",
                        column: x => x.MobileBrigadeId,
                        principalTable: "MobileBrigades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GPSTrackingPoints_MobileVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "MobileVisits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "VisitReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VisitId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportText = table.Column<string>(type: "text", nullable: false),
                    ReportDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StaffSignature = table.Column<string>(type: "text", nullable: true),
                    PatientSignature = table.Column<string>(type: "text", nullable: true),
                    StaffSignatureDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PatientSignatureDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ProcedureResults = table.Column<string>(type: "text", nullable: true),
                    Recommendations = table.Column<string>(type: "text", nullable: true),
                    SyncedToEMK = table.Column<bool>(type: "boolean", nullable: false),
                    SyncedToEMKDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EMKSyncError = table.Column<string>(type: "text", nullable: true),
                    DataProtectionCompliant = table.Column<bool>(type: "boolean", nullable: false),
                    ConsentDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VisitReports_MobileVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "MobileVisits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VisitServices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    VisitId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    StaffId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DurationMinutes = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    Results = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitServices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VisitServices_MobileVisits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "MobileVisits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VisitServices_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VisitServices_Staff_StaffId",
                        column: x => x.StaffId,
                        principalTable: "Staff",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ReportMedia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    FilePath = table.Column<string>(type: "text", nullable: false),
                    ThumbnailPath = table.Column<string>(type: "text", nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    MimeType = table.Column<string>(type: "text", nullable: true),
                    CapturedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Latitude = table.Column<double>(type: "double precision", nullable: true),
                    Longitude = table.Column<double>(type: "double precision", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ContainsPersonalData = table.Column<bool>(type: "boolean", nullable: false),
                    PatientConsentGiven = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportMedia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReportMedia_VisitReports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "VisitReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BedQueueRequests_AssignedBedId",
                table: "BedQueueRequests",
                column: "AssignedBedId");

            migrationBuilder.CreateIndex(
                name: "IX_BedQueueRequests_PatientId",
                table: "BedQueueRequests",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_BedQueueRequests_RequestedWardId",
                table: "BedQueueRequests",
                column: "RequestedWardId");

            migrationBuilder.CreateIndex(
                name: "IX_GPSTrackingPoints_MobileBrigadeId_Timestamp",
                table: "GPSTrackingPoints",
                columns: new[] { "MobileBrigadeId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_GPSTrackingPoints_VisitId",
                table: "GPSTrackingPoints",
                column: "VisitId");

            migrationBuilder.CreateIndex(
                name: "IX_MobileVisits_AppointmentId",
                table: "MobileVisits",
                column: "AppointmentId");

            migrationBuilder.CreateIndex(
                name: "IX_MobileVisits_MobileBrigadeId",
                table: "MobileVisits",
                column: "MobileBrigadeId");

            migrationBuilder.CreateIndex(
                name: "IX_MobileVisits_PatientId",
                table: "MobileVisits",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_MobileVisits_ScheduledDateTime_Status",
                table: "MobileVisits",
                columns: new[] { "ScheduledDateTime", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ReportMedia_ReportId",
                table: "ReportMedia",
                column: "ReportId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteOptimizations_MobileBrigadeId",
                table: "RouteOptimizations",
                column: "MobileBrigadeId");

            migrationBuilder.CreateIndex(
                name: "IX_RouteOptimizations_ScheduledDate",
                table: "RouteOptimizations",
                column: "ScheduledDate");

            migrationBuilder.CreateIndex(
                name: "IX_VisitReports_VisitId",
                table: "VisitReports",
                column: "VisitId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VisitServices_ServiceId",
                table: "VisitServices",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_VisitServices_StaffId",
                table: "VisitServices",
                column: "StaffId");

            migrationBuilder.CreateIndex(
                name: "IX_VisitServices_VisitId",
                table: "VisitServices",
                column: "VisitId");

            migrationBuilder.AddForeignKey(
                name: "FK_BedOccupancies_Beds_BedId",
                table: "BedOccupancies",
                column: "BedId",
                principalTable: "Beds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BedOccupancies_Patients_PatientId",
                table: "BedOccupancies",
                column: "PatientId",
                principalTable: "Patients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BedOccupancies_Beds_BedId",
                table: "BedOccupancies");

            migrationBuilder.DropForeignKey(
                name: "FK_BedOccupancies_Patients_PatientId",
                table: "BedOccupancies");

            migrationBuilder.DropTable(
                name: "BedQueueRequests");

            migrationBuilder.DropTable(
                name: "GPSTrackingPoints");

            migrationBuilder.DropTable(
                name: "ReportMedia");

            migrationBuilder.DropTable(
                name: "RouteOptimizations");

            migrationBuilder.DropTable(
                name: "VisitServices");

            migrationBuilder.DropTable(
                name: "VisitReports");

            migrationBuilder.DropTable(
                name: "MobileVisits");

            migrationBuilder.DropColumn(
                name: "CurrentLatitude",
                table: "MobileBrigades");

            migrationBuilder.DropColumn(
                name: "CurrentLongitude",
                table: "MobileBrigades");

            migrationBuilder.DropColumn(
                name: "GPSTrackingEnabled",
                table: "MobileBrigades");

            migrationBuilder.DropColumn(
                name: "LastLocationUpdate",
                table: "MobileBrigades");

            migrationBuilder.DropColumn(
                name: "TrackingIntervalSeconds",
                table: "MobileBrigades");

            migrationBuilder.DropColumn(
                name: "VehicleType",
                table: "MobileBrigades");

            migrationBuilder.AddForeignKey(
                name: "FK_BedOccupancies_Beds_BedId",
                table: "BedOccupancies",
                column: "BedId",
                principalTable: "Beds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BedOccupancies_Patients_PatientId",
                table: "BedOccupancies",
                column: "PatientId",
                principalTable: "Patients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
