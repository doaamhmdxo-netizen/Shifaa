using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SHIFAA.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicalAndPharmacyOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "UserAccounts",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DateOfBirth",
                table: "UserAccounts",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailNotifications",
                table: "UserAccounts",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "UserAccounts",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SmsNotifications",
                table: "UserAccounts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PatientMedicalRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientUserId = table.Column<int>(type: "int", nullable: false),
                    BloodType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HeightCm = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    WeightKg = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    BloodPressureSystolic = table.Column<int>(type: "int", nullable: true),
                    BloodPressureDiastolic = table.Column<int>(type: "int", nullable: true),
                    HeartRateBpm = table.Column<int>(type: "int", nullable: true),
                    BodyTemperatureC = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    OxygenSaturationPercent = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    BloodGlucoseMgDl = table.Column<decimal>(type: "decimal(6,2)", nullable: true),
                    MeasurementDate = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Allergies = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChronicConditions = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Surgeries = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Medications = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmergencyName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmergencyRelationship = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmergencyPhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PatientMedicalRecords", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PharmacyOrderRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientUserId = table.Column<int>(type: "int", nullable: true),
                    PatientName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PharmacyName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PrescriptionFileName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StoredFileName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FileContentType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeliveryAddress = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DeliveryPhone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PharmacyOrderRecords", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PatientMedicalRecords_PatientUserId",
                table: "PatientMedicalRecords",
                column: "PatientUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyOrderRecords_PatientUserId",
                table: "PharmacyOrderRecords",
                column: "PatientUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PatientMedicalRecords");

            migrationBuilder.DropTable(
                name: "PharmacyOrderRecords");

            migrationBuilder.DropColumn(
                name: "City",
                table: "UserAccounts");

            migrationBuilder.DropColumn(
                name: "DateOfBirth",
                table: "UserAccounts");

            migrationBuilder.DropColumn(
                name: "EmailNotifications",
                table: "UserAccounts");

            migrationBuilder.DropColumn(
                name: "Gender",
                table: "UserAccounts");

            migrationBuilder.DropColumn(
                name: "SmsNotifications",
                table: "UserAccounts");
        }
    }
}
