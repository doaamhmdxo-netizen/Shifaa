using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SHIFAA.Migrations
{
    /// <inheritdoc />
    public partial class SyncUserLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "UserAccounts",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "UserAccounts",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<int>(
                name: "DoctorUserId",
                table: "PrescriptionRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PatientUserId",
                table: "PrescriptionRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AppointmentAt",
                table: "AppointmentRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DoctorUserId",
                table: "AppointmentRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PatientUserId",
                table: "AppointmentRecords",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccounts_Email",
                table: "UserAccounts",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccounts_PhoneNumber",
                table: "UserAccounts",
                column: "PhoneNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRecords_DoctorUserId",
                table: "PrescriptionRecords",
                column: "DoctorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionRecords_PatientUserId",
                table: "PrescriptionRecords",
                column: "PatientUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRecords_DoctorUserId",
                table: "AppointmentRecords",
                column: "DoctorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRecords_DoctorUserId_AppointmentAt",
                table: "AppointmentRecords",
                columns: new[] { "DoctorUserId", "AppointmentAt" },
                unique: true,
                filter: "[DoctorUserId] IS NOT NULL AND [AppointmentAt] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AppointmentRecords_PatientUserId",
                table: "AppointmentRecords",
                column: "PatientUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserAccounts_Email",
                table: "UserAccounts");

            migrationBuilder.DropIndex(
                name: "IX_UserAccounts_PhoneNumber",
                table: "UserAccounts");

            migrationBuilder.DropIndex(
                name: "IX_PrescriptionRecords_DoctorUserId",
                table: "PrescriptionRecords");

            migrationBuilder.DropIndex(
                name: "IX_PrescriptionRecords_PatientUserId",
                table: "PrescriptionRecords");

            migrationBuilder.DropIndex(
                name: "IX_AppointmentRecords_DoctorUserId",
                table: "AppointmentRecords");

            migrationBuilder.DropIndex(
                name: "IX_AppointmentRecords_DoctorUserId_AppointmentAt",
                table: "AppointmentRecords");

            migrationBuilder.DropIndex(
                name: "IX_AppointmentRecords_PatientUserId",
                table: "AppointmentRecords");

            migrationBuilder.DropColumn(
                name: "DoctorUserId",
                table: "PrescriptionRecords");

            migrationBuilder.DropColumn(
                name: "PatientUserId",
                table: "PrescriptionRecords");

            migrationBuilder.DropColumn(
                name: "AppointmentAt",
                table: "AppointmentRecords");

            migrationBuilder.DropColumn(
                name: "DoctorUserId",
                table: "AppointmentRecords");

            migrationBuilder.DropColumn(
                name: "PatientUserId",
                table: "AppointmentRecords");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "UserAccounts",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "UserAccounts",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256);
        }
    }
}
