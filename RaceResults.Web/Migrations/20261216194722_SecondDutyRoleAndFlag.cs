using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RaceResults.Web.Migrations
{
    /// <inheritdoc />
    public partial class SecondDutyRoleAndFlag : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SecondDutyRole",
                table: "VolunteerRoles",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecondDuty",
                table: "VolunteerAssignments",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // C2C seed: Course Setup / Number Collection / On The Day Registration are sources (1),
            // Finish Line Funnel / Finish Line Results / Water Table are targets (2), Event Close Down is overflow (3).
            // Every other seeded role stays at the column default (0 = None).
            foreach (var (id, tier) in new[] { (5, 1), (6, 1), (7, 1), (8, 2), (9, 2), (13, 2), (40, 3) })
            {
                migrationBuilder.UpdateData(
                    table: "VolunteerRoles",
                    keyColumn: "Id",
                    keyValue: id,
                    column: "SecondDutyRole",
                    value: tier);
            }

            // Backfill (same rules as SecondDutyReconciler): someone who also turned up for a source role at the same
            // event has a second duty — their earliest target/overflow row; any further one stays a double-booking.
            migrationBuilder.Sql(@"
UPDATE VolunteerAssignments
SET IsSecondDuty = 1
WHERE Id IN (
      SELECT MIN(r.Id) FROM VolunteerAssignments r
      JOIN VolunteerRoles rr ON rr.Id = r.VolunteerRoleId
      WHERE rr.SecondDutyRole IN (2, 3)
      GROUP BY r.EventId, r.VolunteerId)
  AND EXISTS (
      SELECT 1 FROM VolunteerAssignments src
      JOIN VolunteerRoles sr ON sr.Id = src.VolunteerRoleId
      WHERE src.EventId = VolunteerAssignments.EventId
        AND src.VolunteerId = VolunteerAssignments.VolunteerId
        AND src.IsNoShow = 0
        AND sr.SecondDutyRole = 1);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SecondDutyRole",
                table: "VolunteerRoles");

            migrationBuilder.DropColumn(
                name: "IsSecondDuty",
                table: "VolunteerAssignments");
        }
    }
}
