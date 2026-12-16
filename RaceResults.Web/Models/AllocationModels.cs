namespace RaceResults.Web.Models;

public enum AllocationReason
{
    PrePlaced = 0,
    Eligibility = 1,
    RunAfterRotation = 2,
    Preference = 3,
    Mix = 4,
    Fill = 5,
    /// <summary>Secondary assignment: volunteer also covers a Water Table/Finish Line/Close Down role in
    /// addition to their primary Course Setup/OTD/NC duty (US32 revision - these three no longer run after).</summary>
    SecondDuty = 6
}

public class AllocationCandidate
{
    public int VolunteerId { get; set; }
    public int? PreferredRoleId { get; set; }
    public bool WantsToRunAfter { get; set; }
    public bool WantsNearFinish { get; set; }
    public bool CantWalkFar { get; set; }
    public bool WantsSeated { get; set; }
    public bool WantsRaceHq { get; set; }
    public bool AnyRole { get; set; }
}

public class ProposedAssignment
{
    public int VolunteerId { get; set; }
    public string VolunteerName { get; set; } = string.Empty;
    public int VolunteerRoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public RoleCategory Category { get; set; }
    public bool WillRunAfter { get; set; }
    public AllocationReason Reason { get; set; }

    // Preferences carried through so applying preserves them on the persisted assignment.
    public int? PreferredRoleId { get; set; }
    public bool WantsToRunAfter { get; set; }
    public bool WantsNearFinish { get; set; }
    public bool CantWalkFar { get; set; }
    public bool WantsSeated { get; set; }
    public bool WantsRaceHq { get; set; }
    public bool AnyRole { get; set; }
}

public class AllocationReport
{
    public List<UnfilledRole> UnfilledRoles { get; set; } = new();
    public List<UnplacedCandidate> UnplacedCandidates { get; set; } = new();
    public List<string> PreferencesNotHonoured { get; set; } = new();
    public List<string> Notes { get; set; } = new();
}

public class UnfilledRole
{
    public string RoleName { get; set; } = string.Empty;
    public int Assigned { get; set; }
    public int Default { get; set; }
    public int Min { get; set; }
}

public class UnplacedCandidate
{
    public int VolunteerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public class AllocationDraft
{
    public int EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public DateTime EventDate { get; set; }
    public List<ProposedAssignment> Proposals { get; set; } = new();
    public AllocationReport Report { get; set; } = new();
}

public class AllocationFormInput
{
    public int EventId { get; set; }
    public List<int> SelectedVolunteerIds { get; set; } = new();
    public List<AllocationCandidate> Candidates { get; set; } = new();
}

/// <summary>One row of the allocate grid (US40): the volunteer plus their starting tick/preferences,
/// sourced from the event's saved grid if present, otherwise from the volunteer's defaults.</summary>
public class AllocationGridRow
{
    public Volunteer Volunteer { get; set; } = null!;
    public bool IsSelected { get; set; }
    public AllocationCandidate Candidate { get; set; } = null!;
}
