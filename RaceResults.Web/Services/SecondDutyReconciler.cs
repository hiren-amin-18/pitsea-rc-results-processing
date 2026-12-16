using Microsoft.EntityFrameworkCore;
using RaceResults.Web.Data;
using RaceResults.Web.Models;

namespace RaceResults.Web.Services;

/// <summary>Keeps <see cref="VolunteerAssignment.IsSecondDuty"/> in step with the roster (US32 revision). A volunteer
/// has a second duty at an event only while they also hold a source role there that they turned up for
/// (C2C: Course Setup / OTD / Number Collection), and only one of their reserved-role rows (Water Table / Finish Line / Event Close Down) is the second
/// duty; any further reserved-role row is an ordinary double-booking. Run after any change that adds, removes, or
/// moves an assignment, so removing or editing the primary role can't leave an orphaned second duty behind.</summary>
public static class SecondDutyReconciler
{
    public static async Task ReconcileAsync(RaceResultsDbContext db, int eventId, IEnumerable<int> volunteerIds)
    {
        var ids = volunteerIds.Distinct().ToList();
        if (ids.Count == 0) return;

        var rows = await db.VolunteerAssignments
            .Include(a => a.VolunteerRole)
            .Where(a => a.EventId == eventId && ids.Contains(a.VolunteerId))
            .ToListAsync();

        foreach (var group in rows.GroupBy(a => a.VolunteerId))
        {
            // A no-show source role doesn't count: if they missed Course Setup but did Water Table, that's their only duty.
            var hasSource = group.Any(a => a.VolunteerRole!.SecondDutyRole == SecondDutyRole.Source && !a.IsNoShow);
            // Keep whichever row is already the second duty; otherwise the earliest reserved-role row.
            var secondDuty = hasSource
                ? group.Where(a => a.VolunteerRole!.IsReservedForSecondDuty)
                    .OrderByDescending(a => a.IsSecondDuty)
                    .ThenBy(a => a.Id)
                    .FirstOrDefault()
                : null;

            foreach (var a in group)
            {
                a.IsSecondDuty = ReferenceEquals(a, secondDuty);
            }
        }

        await db.SaveChangesAsync();
    }
}
