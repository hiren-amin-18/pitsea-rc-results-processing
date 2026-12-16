using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using RaceResults.UnitTests.Helpers;
using RaceResults.Web.Data;
using RaceResults.Web.Models;
using RaceResults.Web.Services;

namespace RaceResults.UnitTests;

public class RosterAllocatorTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly IDbContextFactory<RaceResultsDbContext> _factory;
    private readonly VolunteerRegistryService _registry;
    private readonly VolunteerRoleService _roleService;
    private readonly VolunteerRosterService _rosterService;
    private readonly VolunteerStatsService _stats;
    private readonly RosterAllocator _allocator;
    private readonly RosterDraftApplier _applier;

    public RosterAllocatorTests()
    {
        (var factory, _connection) = DbContextHelpers.CreateFactory();
        _factory = factory;
        _registry = new VolunteerRegistryService(factory, NullLogger<VolunteerRegistryService>.Instance);
        _roleService = new VolunteerRoleService(factory, NullLogger<VolunteerRoleService>.Instance);
        _stats = new VolunteerStatsService(factory);
        _rosterService = new VolunteerRosterService(factory, NullLogger<VolunteerRosterService>.Instance, _stats);
        _allocator = new RosterAllocator(factory);
        _applier = new RosterDraftApplier(factory);
    }

    public void Dispose() => _connection.Dispose();

    // ---------- Pre-place wins ----------

    [Fact]
    public async Task PrePlacedVolunteer_PlacedAtPrePlacedRole_EvenWithOtherPreference()
    {
        var ian = await CreateVolunteer("Ian", "Male", member: false);
        await PrePlaceAsync("Marshal Point 7", ian.Id);

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = ian.Id, PreferredRoleId = (await GetRole("Water Table")).Id }
        });

        var prop = Assert.Single(draft.Proposals);
        Assert.Equal("Marshal Point 7", prop.RoleName);
        Assert.Equal(AllocationReason.PrePlaced, prop.Reason);
    }

    // ---------- Eligibility wins over preference ----------

    [Fact]
    public async Task RestrictedRole_RejectsNonAllowListed_EvenIfPreferred()
    {
        var dave = await CreateVolunteer("Dave", "Male");
        var lead = await GetRole("Lead");

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = dave.Id, PreferredRoleId = lead.Id }
        });

        Assert.DoesNotContain(draft.Proposals, p => p.VolunteerRoleId == lead.Id);
    }

    [Fact]
    public async Task RestrictedRole_PicksAllowListedCandidate()
    {
        var hiren = await CreateVolunteer("Hiren", "Male");
        var lead = await GetRole("Lead");
        await AllowListAsync(lead.Id, hiren.Id);

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = hiren.Id }
        });

        Assert.Contains(draft.Proposals, p => p.VolunteerRoleId == lead.Id && p.VolunteerId == hiren.Id);
    }

    // ---------- Run-after rotation ----------
    // C2C no longer has any role with RunAfterCapacity (Course Setup/OTD/NC lost it in the US32 revision);
    // the "prefers fewer run-afters" fairness mechanic is exercised generically via Bluebell 5's Number Pick
    // Up in Bluebell_RunAfterRotation_PoolsAcrossEventTypes below.

    [Fact]
    public async Task C2C_CourseSetupOtdNc_NeverRunAfter()
    {
        // Course Setup, On The Day Registration and Number Collection all have RunAfterCapacity = 0 now,
        // so even a volunteer who asks to run after must not be granted it in these roles.
        var alice = await CreateVolunteer("Alice", "Female");
        var otdRole = await GetRole("On The Day Registration");

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, PreferredRoleId = otdRole.Id, WantsToRunAfter = true }
        });

        var prop = draft.Proposals.Single(p => p.VolunteerRoleId == otdRole.Id);
        Assert.False(prop.WillRunAfter);
    }

    // ---------- Preferences ----------

    [Fact]
    public async Task CantWalkFar_PlacedAtMarshal1Or2()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, CantWalkFar = true }
        });
        var prop = Assert.Single(draft.Proposals);
        Assert.Contains(prop.RoleName, new[] { "Marshal Point 1", "Marshal Point 2" });
    }

    [Fact]
    public async Task NumberCollectionVolunteer_AlsoGetsSecondDuty()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var numberCollection = await GetRole("Number Collection");
        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, PreferredRoleId = numberCollection.Id }
        });

        var prop = Assert.Single(draft.Proposals, p => p.Reason != AllocationReason.SecondDuty);
        Assert.Equal("Number Collection", prop.RoleName);

        var secondDuty = Assert.Single(draft.Proposals, p => p.Reason == AllocationReason.SecondDuty);
        Assert.Equal(alice.Id, secondDuty.VolunteerId);
        Assert.Contains(secondDuty.RoleName, new[] { "Water Table", "Finish Line Funnel", "Finish Line Results" });
    }

    [Fact]
    public async Task SecondDutyRedistribution_OverflowRotates_RecentCloseDownVolunteersPickFirst()
    {
        var courseSetup = await GetRole("Course Setup");
        var numberCollection = await GetRole("Number Collection");
        var otd = await GetRole("On The Day Registration");
        var closeDown = await GetRole("Event Close Down");

        var names = new[] { "CS1", "CS2", "NC1", "NC2", "OTD1", "OTD2", "OTD3", "OTD4" };
        var roleFor = new[] { courseSetup, courseSetup, numberCollection, numberCollection, otd, otd, otd, otd };
        var volunteers = new List<Volunteer>();
        foreach (var name in names) volunteers.Add(await CreateVolunteer(name, "Female"));

        // OTD3 and OTD4 sort last by name, so name-order processing would always leave them in the overflow.
        // They did Close Down at event 1, so at event 2 they should choose first and avoid it.
        var otd3 = volunteers.Single(v => v.Name == "OTD3");
        var otd4 = volunteers.Single(v => v.Name == "OTD4");
        await SeedHistory(1, otd3.Id, closeDown.Id);
        await SeedHistory(1, otd4.Id, closeDown.Id);

        var event2 = await CreateExtraEvent(new DateTime(2026, 5, 13));
        var draft = _allocator.Propose(event2, volunteers
            .Select((v, i) => new AllocationCandidate { VolunteerId = v.Id, PreferredRoleId = roleFor[i].Id })
            .ToList());

        var closeDownIds = draft.Proposals
            .Where(p => p.Reason == AllocationReason.SecondDuty && p.RoleName == "Event Close Down")
            .Select(p => p.VolunteerId)
            .ToList();
        Assert.Equal(2, closeDownIds.Count);
        Assert.DoesNotContain(otd3.Id, closeDownIds);
        Assert.DoesNotContain(otd4.Id, closeDownIds);
    }

    [Fact]
    public async Task SecondDutyRedistribution_PlacesEveryCourseSetupOtdNcVolunteer_OverflowToCloseDown()
    {
        var courseSetup = await GetRole("Course Setup");
        var numberCollection = await GetRole("Number Collection");
        var otd = await GetRole("On The Day Registration");

        var candidates = new List<AllocationCandidate>
        {
            new() { VolunteerId = (await CreateVolunteer("CS1", "Female")).Id, PreferredRoleId = courseSetup.Id },
            new() { VolunteerId = (await CreateVolunteer("CS2", "Female")).Id, PreferredRoleId = courseSetup.Id },
            new() { VolunteerId = (await CreateVolunteer("NC1", "Female")).Id, PreferredRoleId = numberCollection.Id },
            new() { VolunteerId = (await CreateVolunteer("NC2", "Female")).Id, PreferredRoleId = numberCollection.Id },
            new() { VolunteerId = (await CreateVolunteer("OTD1", "Female")).Id, PreferredRoleId = otd.Id },
            new() { VolunteerId = (await CreateVolunteer("OTD2", "Female")).Id, PreferredRoleId = otd.Id },
            new() { VolunteerId = (await CreateVolunteer("OTD3", "Female")).Id, PreferredRoleId = otd.Id },
            new() { VolunteerId = (await CreateVolunteer("OTD4", "Female")).Id, PreferredRoleId = otd.Id },
        };

        var draft = _allocator.Propose(1, candidates);

        var sourceRoleIds = new[] { courseSetup.Id, numberCollection.Id, otd.Id };
        var primaryAssignees = draft.Proposals
            .Where(p => sourceRoleIds.Contains(p.VolunteerRoleId))
            .Select(p => p.VolunteerId).Distinct().ToList();
        Assert.Equal(8, primaryAssignees.Count);

        // Every one of the 8 should pick up exactly one second duty.
        var secondDuties = draft.Proposals.Where(p => p.Reason == AllocationReason.SecondDuty).ToList();
        Assert.Equal(8, secondDuties.Count);
        Assert.All(secondDuties, p => Assert.Contains(p.RoleName,
            new[] { "Water Table", "Finish Line Funnel", "Finish Line Results", "Event Close Down" }));

        // Water Table(2) + Finish Line Funnel(2) + Finish Line Results(2) = 6 slots; the remaining 2 overflow
        // to Event Close Down, which has no minimum of its own.
        Assert.Equal(2, secondDuties.Count(p => p.RoleName == "Event Close Down"));
    }

    // ---------- First-aid enforcement ----------

    [Fact]
    public async Task NonFirstAidVolunteer_NotProposedForFirstAidRole_EvenIfPreferred()
    {
        var bob = await CreateVolunteer("Bob", "Male", firstAid: false);
        var firstAidPrizes = await GetRole("First Aid and Prizes");

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = bob.Id, PreferredRoleId = firstAidPrizes.Id }
        });

        Assert.DoesNotContain(draft.Proposals, p => p.VolunteerRoleId == firstAidPrizes.Id);
        // Bob will be placed elsewhere or end up unplaced — both are acceptable.
    }

    // ---------- Mix across season ----------

    [Fact]
    public async Task MixUp_PrefersRoleNotRecentlyDoneByCandidate()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var bob = await CreateVolunteer("Bob", "Male");

        var waterTable = await GetRole("Water Table");

        // History: Alice did Water Table at event 1; Bob did not.
        await SeedHistory(1, alice.Id, waterTable.Id);

        // Allocate event 2.
        var event2 = await CreateExtraEvent(new DateTime(2026, 5, 13));
        var draft = _allocator.Propose(event2, new[] {
            new AllocationCandidate { VolunteerId = alice.Id },
            new AllocationCandidate { VolunteerId = bob.Id }
        });

        var waterTableProps = draft.Proposals.Where(p => p.VolunteerRoleId == waterTable.Id).ToList();
        // If Water Table appears in the draft for one of them, prefer the one who didn't do it last time.
        if (waterTableProps.Count == 1)
        {
            Assert.NotEqual(alice.Id, waterTableProps[0].VolunteerId);
        }
    }

    // ---------- Marshal gender mix ----------

    [Fact]
    public async Task MarshalGenderMix_MixedPairProducedWhenPossible()
    {
        // Three candidates: 2F + 1M. Marshal Point 3 takes 2; expect at least one M and one F.
        var f1 = await CreateVolunteer("F1", "Female");
        var f2 = await CreateVolunteer("F2", "Female");
        var m1 = await CreateVolunteer("M1", "Male");

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = f1.Id, PreferredRoleId = (await GetRole("Marshal Point 3")).Id },
            new AllocationCandidate { VolunteerId = f2.Id, PreferredRoleId = (await GetRole("Marshal Point 3")).Id },
            new AllocationCandidate { VolunteerId = m1.Id, AnyRole = true }
        });

        var mp3 = (await GetRole("Marshal Point 3")).Id;
        var mp3Assignees = draft.Proposals.Where(p => p.VolunteerRoleId == mp3).Select(p => p.VolunteerId).ToList();
        if (mp3Assignees.Count >= 2)
        {
            await using var db = _factory.CreateDbContext();
            var genders = db.Volunteers.Where(v => mp3Assignees.Contains(v.Id)).Select(v => v.Gender).ToList();
            Assert.True(genders.Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1,
                $"Expected mixed genders at Marshal Point 3 when possible; got {string.Join(",", genders)}.");
        }
    }

    // ---------- Apply step ----------

    [Fact]
    public async Task ApplyDraft_PersistsAssignments()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var numberCollection = await GetRole("Number Collection");
        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, PreferredRoleId = numberCollection.Id }
        });
        Assert.NotEmpty(draft.Proposals);

        var result = await _applier.ApplyAsync(draft);
        Assert.True(result.Success);

        var roster = _rosterService.GetRoster(1);
        Assert.Equal(draft.Proposals.Count, roster.TotalAssigned + roster.SecondDutyCount);
    }

    [Fact]
    public async Task ApplyDraft_PersistsSecondDutyFlag_AndIsNotDoubleBooked()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var numberCollection = await GetRole("Number Collection");
        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, PreferredRoleId = numberCollection.Id }
        });
        Assert.Contains(draft.Proposals, p => p.Reason == AllocationReason.SecondDuty);

        var result = await _applier.ApplyAsync(draft);
        Assert.True(result.Success);
        Assert.DoesNotContain(result.Warnings, w => w.Contains("also assigned"));

        await using var db = _factory.CreateDbContext();
        var rows = db.VolunteerAssignments.Where(a => a.VolunteerId == alice.Id).ToList();
        Assert.Equal(2, rows.Count);
        Assert.False(rows.Single(r => r.VolunteerRoleId == numberCollection.Id).IsSecondDuty);
        Assert.True(rows.Single(r => r.VolunteerRoleId != numberCollection.Id).IsSecondDuty);
        Assert.DoesNotContain(alice.Id, _rosterService.GetRoster(1).DoubleBookedVolunteerIds);
    }

    [Fact]
    public async Task ApplyDraft_SecondDutyWithPrimaryUnticked_IsSavedAsOrdinaryAssignment()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var numberCollection = await GetRole("Number Collection");
        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, PreferredRoleId = numberCollection.Id }
        });
        // Organiser unticks the Number Collection row and applies only the second duty.
        draft.Proposals.RemoveAll(p => p.Reason != AllocationReason.SecondDuty);

        var result = await _applier.ApplyAsync(draft);
        Assert.True(result.Success);

        await using var db = _factory.CreateDbContext();
        var row = db.VolunteerAssignments.Single(a => a.VolunteerId == alice.Id);
        Assert.False(row.IsSecondDuty);
        // So it counts as her volunteering for the event.
        Assert.Equal(1, Assert.Single(_stats.GetSeasonStats(2026).VolunteerProfiles).Assignments);
    }

    // ---------- Second duty driven by role setting, not name ----------

    [Fact]
    public async Task SecondDuty_FollowsRoleSetting_AfterRename()
    {
        await using (var db = _factory.CreateDbContext())
        {
            // Rename every target and leave only Water Table (renamed) as a target, so the second duty must land there.
            var water = db.VolunteerRoles.Single(r => r.Name == "Water Table" && r.EventType == EventType.CrownToCrown);
            water.Name = "Drinks Station";
            foreach (var r in db.VolunteerRoles.Where(r => r.EventType == EventType.CrownToCrown
                         && (r.Name == "Finish Line Funnel" || r.Name == "Finish Line Results")))
            {
                r.SecondDutyRole = SecondDutyRole.None;
            }
            await db.SaveChangesAsync();
        }
        var alice = await CreateVolunteer("Alice", "Female");
        var courseSetup = await GetRole("Course Setup");

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, PreferredRoleId = courseSetup.Id }
        });

        var second = Assert.Single(draft.Proposals, p => p.Reason == AllocationReason.SecondDuty);
        Assert.Equal("Drinks Station", second.RoleName);
    }

    // ---------- Top-up of second-duty targets ----------

    [Fact]
    public async Task SpareVolunteers_TopUpTargetBelowMinimum_BeforeOptionalRoles()
    {
        await using (var db = _factory.CreateDbContext())
        {
            // Strip C2C down to Course Setup (1 slot), Water Table (min 2), Event Close Down and Photographer
            // (optional), so there are spare volunteers left after the core passes.
            var keep = new[] { "Course Setup", "Water Table", "Event Close Down", "Photographer" };
            foreach (var r in db.VolunteerRoles.Where(r => r.EventType == EventType.CrownToCrown))
            {
                r.IsActive = keep.Contains(r.Name);
                if (r.Name == "Course Setup") { r.DefaultCount = 1; r.MinCount = 1; }
            }
            await db.SaveChangesAsync();
        }
        var courseSetup = await GetRole("Course Setup");
        var cs = await CreateVolunteer("Casey", "Female");
        var spareA = await CreateVolunteer("Ann", "Female");
        var spareB = await CreateVolunteer("Ben", "Male");

        var draft = _allocator.Propose(1, new[] {
            new AllocationCandidate { VolunteerId = cs.Id, PreferredRoleId = courseSetup.Id },
            new AllocationCandidate { VolunteerId = spareA.Id, AnyRole = true },
            new AllocationCandidate { VolunteerId = spareB.Id, AnyRole = true }
        });

        var water = draft.Proposals.Where(p => p.RoleName == "Water Table").ToList();
        Assert.Equal(2, water.Count);
        Assert.Contains(water, p => p.VolunteerId == cs.Id && p.Reason == AllocationReason.SecondDuty);
        // Ann is first by name, so she tops Water Table up to its minimum of 2 as her only duty.
        Assert.Contains(water, p => p.VolunteerId == spareA.Id && p.Reason == AllocationReason.Fill);
        // With Water Table at minimum, the optional role opens for whoever is left.
        Assert.Contains(draft.Proposals, p => p.VolunteerId == spareB.Id && p.RoleName == "Photographer");
        Assert.DoesNotContain(draft.Report.Notes, n => n.Contains("below minimum"));
    }

    // ---------- Bluebell 5 (US34) ----------

    [Fact]
    public async Task Bluebell_WantsRaceHq_PlacedInRaceHqCategory()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var bluebell = await CreateBluebellEvent(new DateTime(2026, 5, 17));

        var draft = _allocator.Propose(bluebell, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, WantsRaceHq = true }
        });

        var prop = Assert.Single(draft.Proposals);
        Assert.Equal(RoleCategory.RaceHq, prop.Category);
        Assert.Equal(AllocationReason.Preference, prop.Reason);
    }

    [Fact]
    public async Task Bluebell_WantsStartFinish_PlacedInFinishArea()
    {
        // Bluebell reuses WantsNearFinish for the Start/Finish preference.
        var alice = await CreateVolunteer("Alice", "Female");
        var bluebell = await CreateBluebellEvent(new DateTime(2026, 5, 17));

        var draft = _allocator.Propose(bluebell, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, WantsNearFinish = true }
        });

        var prop = Assert.Single(draft.Proposals);
        Assert.Equal(RoleCategory.FinishArea, prop.Category);
    }

    [Fact]
    public async Task Bluebell_RunAfter_OnlyHonouredInRaceHqRoles()
    {
        // Only Number Pick Up, On The Day Registration, Car Park Marshal carry RunAfterCapacity at Bluebell.
        // A candidate who wants to run after should land in one of those, not Timekeeping/Water Table/etc.
        var alice = await CreateVolunteer("Alice", "Female");
        var bluebell = await CreateBluebellEvent(new DateTime(2026, 5, 17));

        var draft = _allocator.Propose(bluebell, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, WantsToRunAfter = true }
        });

        var prop = Assert.Single(draft.Proposals);
        Assert.True(prop.WillRunAfter, "Expected run-after to be honoured.");
        Assert.Contains(prop.RoleName, new[] { "Number Pick Up", "On The Day Registration", "Car Park Marshal" });
    }

    [Fact]
    public async Task Bluebell_RunAfterCapacityExhausted_ExtraRunAfterCandidatesStillPlaced()
    {
        // Bluebell has 6 run-after slots (Number Pick Up 3, OTD 1, Car Park Marshal 2). A 7th volunteer who
        // wants to run after must still be placed somewhere, just without running after.
        var bluebell = await CreateBluebellEvent(new DateTime(2026, 5, 17));
        var candidates = new List<AllocationCandidate>();
        for (var i = 1; i <= 7; i++)
        {
            candidates.Add(new AllocationCandidate { VolunteerId = (await CreateVolunteer($"Runner{i}", "Female")).Id, WantsToRunAfter = true });
        }

        var draft = _allocator.Propose(bluebell, candidates);

        Assert.Empty(draft.Report.UnplacedCandidates);
        Assert.Equal(7, draft.Proposals.Select(p => p.VolunteerId).Distinct().Count());
        Assert.Equal(6, draft.Proposals.Count(p => p.WillRunAfter));
    }

    [Fact]
    public async Task Bluebell_RunAfterRotation_PoolsAcrossEventTypes()
    {
        // Alice ran-after at C2C event 1; Bob did not. At Bluebell, Bob should get the run-after slot.
        var alice = await CreateVolunteer("Alice", "Female");
        var bob = await CreateVolunteer("Bob", "Male");
        var c2cNumberCollection = await GetRole("Number Collection");
        await SeedHistoryRunAfter(1, alice.Id, c2cNumberCollection.Id);

        var bluebell = await CreateBluebellEvent(new DateTime(2026, 5, 17));

        var draft = _allocator.Propose(bluebell, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, WantsToRunAfter = true },
            new AllocationCandidate { VolunteerId = bob.Id, WantsToRunAfter = true }
        });

        var firstRunAfter = draft.Proposals.First(p => p.WillRunAfter);
        Assert.Equal(bob.Id, firstRunAfter.VolunteerId);
    }

    [Fact]
    public async Task Bluebell_RoleMixUp_MatchesByName_AcrossEventTypes()
    {
        // Alice did "Timekeeping" at C2C event 1; both timekeeping roles share the name. At Bluebell
        // the allocator should prefer Bob for Timekeeping and steer Alice elsewhere.
        var alice = await CreateVolunteer("Alice", "Female");
        var bob = await CreateVolunteer("Bob", "Male");
        var c2cTimekeeping = await GetRole("Timekeeping");
        await SeedHistory(1, alice.Id, c2cTimekeeping.Id);

        var bluebell = await CreateBluebellEvent(new DateTime(2026, 5, 17));
        var bluebellTimekeeping = await GetRole("Timekeeping", EventType.Bluebell5);

        var draft = _allocator.Propose(bluebell, new[] {
            new AllocationCandidate { VolunteerId = alice.Id },
            new AllocationCandidate { VolunteerId = bob.Id }
        });

        var tkProps = draft.Proposals.Where(p => p.VolunteerRoleId == bluebellTimekeeping.Id).ToList();
        if (tkProps.Count == 1)
        {
            Assert.NotEqual(alice.Id, tkProps[0].VolunteerId);
        }
    }

    [Fact]
    public async Task Bluebell_ApplyDraft_PersistsWantsRaceHq()
    {
        var alice = await CreateVolunteer("Alice", "Female");
        var bluebell = await CreateBluebellEvent(new DateTime(2026, 5, 17));

        var draft = _allocator.Propose(bluebell, new[] {
            new AllocationCandidate { VolunteerId = alice.Id, WantsRaceHq = true }
        });

        var result = await _applier.ApplyAsync(draft);
        Assert.True(result.Success);

        await using var db = _factory.CreateDbContext();
        var persisted = db.VolunteerAssignments.Single(a => a.EventId == bluebell && a.VolunteerId == alice.Id);
        Assert.True(persisted.WantsRaceHq);
    }

    // ---------- Helpers ----------

    private async Task<Volunteer> CreateVolunteer(string name, string gender, bool firstAid = false, bool member = true)
    {
        await _registry.CreateAsync(new VolunteerInput
        {
            Name = name, Gender = gender, IsClubMember = member, IsFirstAidTrained = firstAid
        });
        await using var db = _factory.CreateDbContext();
        return db.Volunteers.Single(v => v.Name == name);
    }

    private async Task<VolunteerRole> GetRole(string name, EventType eventType = EventType.CrownToCrown)
    {
        await using var db = _factory.CreateDbContext();
        return db.VolunteerRoles.Single(r => r.Name == name && r.EventType == eventType);
    }

    private async Task<int> CreateBluebellEvent(DateTime date)
    {
        await using var db = _factory.CreateDbContext();
        var ev = new RaceEvent
        {
            EventName = $"Bluebell 5 - {date:MMM yyyy}",
            EventDate = date,
            EventType = EventType.Bluebell5
        };
        db.Events.Add(ev);
        await db.SaveChangesAsync();
        return ev.Id;
    }

    private async Task PrePlaceAsync(string roleName, int volunteerId)
    {
        await using var db = _factory.CreateDbContext();
        var role = db.VolunteerRoles.Single(r => r.Name == roleName && r.EventType == EventType.CrownToCrown);
        role.PrePlacedVolunteerId = volunteerId;
        await db.SaveChangesAsync();
    }

    private async Task AllowListAsync(int roleId, int volunteerId)
    {
        await using var db = _factory.CreateDbContext();
        db.VolunteerRoleEligibilities.Add(new VolunteerRoleEligibility { VolunteerRoleId = roleId, VolunteerId = volunteerId });
        await db.SaveChangesAsync();
    }

    private async Task SeedHistory(int eventId, int volunteerId, int roleId)
    {
        await using var db = _factory.CreateDbContext();
        db.VolunteerAssignments.Add(new VolunteerAssignment
        {
            EventId = eventId, VolunteerId = volunteerId, VolunteerRoleId = roleId
        });
        await db.SaveChangesAsync();
    }

    private async Task SeedHistoryRunAfter(int eventId, int volunteerId, int roleId)
    {
        await using var db = _factory.CreateDbContext();
        db.VolunteerAssignments.Add(new VolunteerAssignment
        {
            EventId = eventId, VolunteerId = volunteerId, VolunteerRoleId = roleId, WillRunAfter = true
        });
        await db.SaveChangesAsync();
    }

    private async Task<int> CreateExtraEvent(DateTime date)
    {
        await using var db = _factory.CreateDbContext();
        var ev = new RaceEvent
        {
            EventName = $"Crown to Crown - {date:MMM yyyy}",
            EventDate = date,
            EventType = EventType.CrownToCrown
        };
        db.Events.Add(ev);
        await db.SaveChangesAsync();
        return ev.Id;
    }
}
