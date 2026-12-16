using System.ComponentModel.DataAnnotations;

namespace RaceResults.Web.Models;

/// <summary>A role's part in second-duty redistribution (US32 revision). Set per role in the admin UI, so renaming
/// a role doesn't switch the rule off. Crown to Crown seeds Course Setup / On The Day Registration / Number
/// Collection as sources, Water Table / Finish Line Funnel / Finish Line Results as targets, and Event Close Down
/// as overflow.</summary>
public enum SecondDutyRole
{
    [Display(Name = "None")]
    None = 0,

    /// <summary>Volunteers here can't run the race, so each one also picks up a second duty.</summary>
    [Display(Name = "Source (gets a second duty)")]
    Source = 1,

    /// <summary>Reserved for second duties; filled by fairness rotation. Spare volunteers top it up to its minimum.</summary>
    [Display(Name = "Target (filled by second duties)")]
    Target = 2,

    /// <summary>Reserved for second duties; only takes whoever is left once every target is full.</summary>
    [Display(Name = "Overflow (leftover second duties)")]
    Overflow = 3
}
