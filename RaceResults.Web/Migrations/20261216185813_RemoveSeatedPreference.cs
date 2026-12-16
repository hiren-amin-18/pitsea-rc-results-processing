using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RaceResults.Web.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSeatedPreference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DefaultWantsSeated",
                table: "Volunteers");

            migrationBuilder.DropColumn(
                name: "WantsSeated",
                table: "VolunteerAssignments");

            migrationBuilder.DropColumn(
                name: "WantsSeated",
                table: "AllocationCandidateRecords");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DefaultWantsSeated",
                table: "Volunteers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WantsSeated",
                table: "VolunteerAssignments",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WantsSeated",
                table: "AllocationCandidateRecords",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }
    }
}
