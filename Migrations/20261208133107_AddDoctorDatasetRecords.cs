using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SHIFAA.Migrations
{
    /// <inheritdoc />
    public partial class AddDoctorDatasetRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DoctorDatasetRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SourceRecordId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ScraperOrder = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Specialization = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ConsultationFeeEGP = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    AverageRating = table.Column<decimal>(type: "decimal(3,2)", nullable: true),
                    WaitingTimeMinutes = table.Column<int>(type: "int", nullable: true),
                    ClinicLocation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReviewCount = table.Column<int>(type: "int", nullable: true),
                    ProfileViews = table.Column<int>(type: "int", nullable: true),
                    SourcePage = table.Column<int>(type: "int", nullable: true),
                    DataQualityNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DoctorDatasetRecords", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DoctorDatasetRecords_SourceRecordId",
                table: "DoctorDatasetRecords",
                column: "SourceRecordId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DoctorDatasetRecords");
        }
    }
}
