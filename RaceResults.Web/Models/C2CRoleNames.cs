namespace RaceResults.Web.Models;

/// <summary>Crown to Crown role names the allocator keys behaviour on. Renaming one of these roles in the
/// admin UI switches the related allocation rule off, so keep these in step with the seed.</summary>
public static class C2CRoleNames
{
    public const string CourseSetup = "Course Setup";
    public const string NumberCollection = "Number Collection";
    public const string OnTheDayRegistration = "On The Day Registration";
    public const string WaterTable = "Water Table";
    public const string FinishLineFunnel = "Finish Line Funnel";
    public const string FinishLineResults = "Finish Line Results";
    public const string EventCloseDown = "Event Close Down";

    /// <summary>Roles whose volunteers each pick up a second duty.</summary>
    public static readonly IReadOnlyList<string> SecondDutySources = [CourseSetup, OnTheDayRegistration, NumberCollection];

    /// <summary>Second-duty roles filled first, by fairness rotation.</summary>
    public static readonly IReadOnlyList<string> SecondDutyPrimaries = [WaterTable, FinishLineFunnel, FinishLineResults];

    /// <summary>True for the C2C roles reserved for second duties, which can't be anyone's preferred role.</summary>
    public static bool IsSecondDutyTarget(VolunteerRole role) =>
        role.EventType == EventType.CrownToCrown
        && (SecondDutyPrimaries.Contains(role.Name) || role.Name == EventCloseDown);
}
