using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewSCG.Migrations
{
    /// <inheritdoc />
    public partial class AddDetailedDiseaseFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DetailedDescription",
                table: "Diseases",
                type: "nvarchar(max)",
                maxLength: 5000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EconomicImpact",
                table: "Diseases",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FavorableConditions",
                table: "Diseases",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreventionMethods",
                table: "Diseases",
                type: "nvarchar(3000)",
                maxLength: 3000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SpreadRate",
                table: "Diseases",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TreatmentSteps",
                table: "Diseases",
                type: "nvarchar(max)",
                maxLength: 5000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VisualSymptoms",
                table: "Diseases",
                type: "nvarchar(3000)",
                maxLength: 3000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WhenToConsultExpert",
                table: "Diseases",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DetailedDescription",
                table: "Diseases");

            migrationBuilder.DropColumn(
                name: "EconomicImpact",
                table: "Diseases");

            migrationBuilder.DropColumn(
                name: "FavorableConditions",
                table: "Diseases");

            migrationBuilder.DropColumn(
                name: "PreventionMethods",
                table: "Diseases");

            migrationBuilder.DropColumn(
                name: "SpreadRate",
                table: "Diseases");

            migrationBuilder.DropColumn(
                name: "TreatmentSteps",
                table: "Diseases");

            migrationBuilder.DropColumn(
                name: "VisualSymptoms",
                table: "Diseases");

            migrationBuilder.DropColumn(
                name: "WhenToConsultExpert",
                table: "Diseases");
        }
    }
}
