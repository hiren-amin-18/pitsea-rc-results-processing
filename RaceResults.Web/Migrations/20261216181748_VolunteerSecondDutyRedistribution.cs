using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RaceResults.Web.Migrations
{
    /// <inheritdoc />
    public partial class VolunteerSecondDutyRedistribution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "VolunteerRoles",
                keyColumn: "Id",
                keyValue: 6,
                column: "RunAfterCapacity",
                value: 0);

            migrationBuilder.UpdateData(
                table: "VolunteerRoles",
                keyColumn: "Id",
                keyValue: 7,
                column: "RunAfterCapacity",
                value: 0);

            migrationBuilder.UpdateData(
                table: "VolunteerRoles",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "DefaultCount", "MaxCount" },
                values: new object[] { 2, 2 });

            migrationBuilder.InsertData(
                table: "VolunteerRoles",
                columns: new[] { "Id", "Category", "DefaultCount", "EventType", "HasEligibilityRestriction", "IsActive", "IsGenericPreference", "IsOptional", "MaxCount", "MinCount", "Name", "PrePlacedVolunteerId", "RequiresFirstAid", "RunAfterCapacity", "SortOrder" },
                values: new object[] { 40, 1, 4, 0, false, true, false, true, 4, 0, "Event Close Down", null, false, 0, 14 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "VolunteerRoles",
                keyColumn: "Id",
                keyValue: 40);

            migrationBuilder.UpdateData(
                table: "VolunteerRoles",
                keyColumn: "Id",
                keyValue: 6,
                column: "RunAfterCapacity",
                value: 1);

            migrationBuilder.UpdateData(
                table: "VolunteerRoles",
                keyColumn: "Id",
                keyValue: 7,
                column: "RunAfterCapacity",
                value: 2);

            migrationBuilder.UpdateData(
                table: "VolunteerRoles",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "DefaultCount", "MaxCount" },
                values: new object[] { 1, 1 });
        }
    }
}
