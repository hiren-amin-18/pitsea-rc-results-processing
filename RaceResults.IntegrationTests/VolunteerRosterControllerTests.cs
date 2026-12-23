using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RaceResults.Web.Data;
using RaceResults.Web.Models;

namespace RaceResults.IntegrationTests;

public class VolunteerRosterControllerTests : IClassFixture<RaceResultsWebFactory>
{
    private readonly RaceResultsWebFactory _factory;
    private readonly HttpClient _client;

    public VolunteerRosterControllerTests(RaceResultsWebFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }

    // Posts to the URL the page itself renders, so a form action that no POST route accepts is caught.
    [Fact]
    public async Task QuickAssign_SubmittingRenderedForm_AssignsTickedVolunteers()
    {
        var dbFactory = _factory.Services.GetRequiredService<IDbContextFactory<RaceResultsDbContext>>();
        int eventId, roleId;
        int[] volunteerIds;
        await using (var db = await dbFactory.CreateDbContextAsync())
        {
            var raceEvent = new RaceEvent
            {
                EventName = "Quick Assign Test",
                EventDate = new DateTime(2026, 7, 3),
                EventType = EventType.CrownToCrown
            };
            var volunteers = new[] { new Volunteer { Name = "Quick One" }, new Volunteer { Name = "Quick Two" } };
            db.Events.Add(raceEvent);
            db.Volunteers.AddRange(volunteers);
            await db.SaveChangesAsync();

            eventId = raceEvent.Id;
            volunteerIds = volunteers.Select(v => v.Id).ToArray();
            roleId = (await db.VolunteerRoles.FirstAsync(r => r.EventType == EventType.CrownToCrown
                && r.IsActive && !r.IsGenericPreference && !r.RequiresFirstAid && r.MaxCount >= 2)).Id;
        }

        var html = await _client.GetStringAsync($"/Events/{eventId}/Roster/QuickAssign/{roleId}");
        var form = Regex.Match(html, "<form[^>]*action=\"(?<url>[^\"]*QuickAssign[^\"]*)\".*?</form>", RegexOptions.Singleline);
        Assert.True(form.Success, "Quick assign form not found");

        var fields = Regex.Matches(form.Value, "<input[^>]*type=\"hidden\"[^>]*>")
            .Select(m => new KeyValuePair<string, string>(
                Regex.Match(m.Value, "name=\"([^\"]*)\"").Groups[1].Value,
                Regex.Match(m.Value, "value=\"([^\"]*)\"").Groups[1].Value))
            .Concat(volunteerIds.Select(id => new KeyValuePair<string, string>("volunteerIds", id.ToString())));

        var response = await _client.PostAsync(form.Groups["url"].Value, new FormUrlEncodedContent(fields));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Events/{eventId}/Roster", response.Headers.Location?.ToString());

        await using var verify = await dbFactory.CreateDbContextAsync();
        var assigned = await verify.VolunteerAssignments
            .Where(a => a.EventId == eventId && a.VolunteerRoleId == roleId)
            .Select(a => a.VolunteerId).OrderBy(id => id).ToListAsync();
        Assert.Equal(volunteerIds.Order(), assigned);
    }
}
