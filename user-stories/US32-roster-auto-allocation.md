# US32 - Automated Roster Allocation

**Status:** ✅ Complete

## As a
Race organiser

## I want
The system to capture each volunteer's preferences for an event and generate a rough role allocation against the club's rules

## So that (main directive)
The volunteering is **mixed up across the year** — no one person does the same role over and over, and no one dominates the easy "volunteer then run after" roles — and I start from a sensible draft instead of a blank roster.

---

## Background

US28 gives us the volunteer register, the role catalogue with its complement, and a roster I can build and edit by hand. This story adds the intelligence on top: take the people signed up for an event, the preferences they've expressed, and the season's history so far, and propose a fair allocation that the organiser then refines.

This is the heaviest, most rule-driven part of the volunteering feature, which is why it's split out. It depends entirely on [[US28-volunteer-roster]] for its data and hands its output back to US28's editable roster.

This story covers **Crown to Crown (C2C)**. Bluebell 5 will need an equivalent allocator with its own complement; separate story, out of scope here.

## Volunteer Preferences (captured per event sign-up)

Volunteers may request things when they sign up for an event. These are recorded per volunteer per event and fed into the allocation:

- **Specific role** — asks to do a named role, including the generic **Marshal (any point)** sentinel (see below).
- **Run after** — wants to volunteer then run; honoured only in a role with run-after capacity (US28). It's a soft preference: if no run-after slot is left the volunteer is still placed, just not to run after. At C2C no role carries run-after capacity any more (see rule 8), so the checkbox is hidden there. Bluebell 5 still has run-after roles.
- **Near the finish area** — prefers a Finish Area role.
- **Can't walk far** — marshal only at Points 1 or 2 (Point 6 if necessary).
- **Any role** — no preference; resolved last, once specific requests are placed.

The former **Wants to be seated** preference (Number Collection / On The Day Registration) was removed: those roles now always come with a standing second duty, so a seated request couldn't be honoured.

## Role Flags

- **Optional** — Shadow Lead, Photographer, Metal Gate. These are desirable extras but must not be filled until all mandatory roles reach their minimum counts. The allocator defers them to a final pass and notes in the report if they are skipped.
- **Generic preference sentinel** — "Marshal (any point)" is a special role with zero physical slots. A volunteer who selects it is placed in whichever open Marshal Point needs filling most (least-recently-done first), after all specific marshal-point preferences have been honoured. The sentinel never appears in the unfilled-roles report.

## Auto-Allocation Rules

Given the volunteers signed up for an event and their preferences, the system produces a **rough allocation** by applying, in priority order:

1. **Pre-placed fixtures** — Ian is always pre-placed at Marshal Point 7 (with his dog Shane) before allocation begins; if signed up, he fills one of that point's slots automatically and is excluded from the rest of the allocation.
2. **Eligibility constraints** — only eligible volunteers for restricted roles (Lead, Results, first-aid roles), per the role definitions in US28.
3. **Rotate the run-after roles above all else** — roles where a volunteer can run after are the easy option, so spread them across the season first: prefer people who have had fewest run-after slots this year. At C2C this pass currently has nothing to do, since Course Setup, On The Day Registration and Number Collection no longer carry run-after capacity (see rule 8); it still applies at Bluebell 5.
4. **Honour specific preferences** — specific role, run-after, near finish, can't-walk-far — subject to the rules above.
   - **4a₂. Generic marshal preference** — volunteers who selected "Marshal (any point)" are placed into the open Marshal Point they've done least recently, after all specific marshal-point preferences are resolved.
5. **Mix up roles across the season** — balance each volunteer's roles across the **whole season to date**, not just versus the previous event; avoid repeating someone's recent role and spread roles so no one dominates (the main directive).
6. **Male/female mix at marshal points** — where possible, pair a mix of genders at each marshal point.
7. **Fill remaining roles** — place "any role" volunteers and anyone left into the unfilled complement.
8. **Second-duty redistribution** — Driven by each role's **Second duty** setting (None / Source / Target / Overflow, editable on the roles admin page, so renaming a role doesn't switch the rule off); C2C seeds it as below. Course Setup, On The Day Registration and Number Collection no longer carry run-after capacity, so instead every volunteer placed in one of those three roles is additionally assigned a second duty: Water Table, Finish Line Funnel, or Finish Line Results, picking whichever they've done least recently this season (fairness rotation, same tie-break as rule 5's mix-up pass). If all three are full, the overflow goes to **Event Close Down** (helps the run director put equipment back in the lockup while runners are out on the course) — a pure-overflow role with no minimum count. The overflow rotates too: whoever did Event Close Down most recently this season chooses their second duty first. Water Table, Finish Line Funnel, Finish Line Results and Event Close Down are all **reserved** and excluded from passes 1–7 so they are filled exclusively by this redistribution; they don't appear in the preferred-role drop-downs. The report notes when any of the three primary roles falls below its minimum, or when a source volunteer got no second duty because every slot was full. If there aren't enough source volunteers to bring a target role up to its minimum, **spare unplaced volunteers top it up** (as their only duty) before any optional role is opened; target roles count towards the "mandatory minimums met" gate. Dual-assigned volunteers appear twice in the draft with the second row marked "Second duty (also Course Setup/OTD/NC)". On Apply the second row is saved with an **IsSecondDuty** flag: it is shown as "(second duty)" on the roster, is not flagged as a double-booking, and does not count as an extra volunteering instance in stats (one instance per volunteer per event). The flag is kept in step with the roster: it only holds while the volunteer still has a Course Setup/OTD/NC role at that event that they turned up for (removing, editing, unticking, not copying or marking the primary a no-show turns it back into an ordinary assignment; clearing the no-show restores it), and a volunteer has at most one second duty per event — a further Water Table/Finish Line/Close Down row is warned as a double-booking (whichever order the roles are added in). Only one role per event type may be the overflow role. The roster heading and the PDF/Excel exports count second duties separately; the PDF marks them "(second duty)" and Excel has a "Second Duty?" column.
9. **Optional roles** — once all mandatory minimums are met, any remaining unplaced candidates are placed into Shadow Lead, Photographer, and Metal Gate. If mandatory minimums are not yet met, optional slots are skipped and a report note explains why.

The allocator is **best-effort**: it flags unfilled roles and over-/under-complement roles rather than refusing to produce a roster, and it never invents constraints — if there aren't enough eligible people, it leaves the role short and says so.

## Acceptance Criteria

1. Before an event, volunteers can be signed up with their **preferences** for that event (the preference set above).
2. The system generates a **rough auto-allocation** honouring all the allocation rules in priority order, drawing on the season's assignment history (US28) to drive rotation and mix-up.
3. Pre-placed fixtures (Ian at Marshal 7) and eligibility constraints are applied first; then rotation of the **run-after roles** takes precedence over the general role mix-up, which in turn takes precedence over the gender mix at marshal points. Role mix-up balances across the **whole season to date**.
4. The generated allocation is produced as a **draft handed to US28's roster**, where it is fully editable by the organiser; the allocator never locks an assignment.
5. The allocator **reports** unfilled roles, over-/under-complement roles, any preferences it could not honour, and notes for optional-role deferral and second-duty redistribution shortfalls, so the organiser knows what to fix by hand.
6. Re-running the allocation for an event is safe and does not overwrite manual edits without the organiser confirming.
7. The allocation logic lives in the **service layer with thorough unit test coverage** — edge cases: more demand than run-after capacity (Bluebell 5), an event with no history (first of the season), restricted roles with no eligible volunteer present, all-"any role" sign-ups, marshal points where a gender mix isn't achievable, generic-preference sentinel candidates, and events with more Course Setup/OTD/NC volunteers than Water Table/Finish Line/Close Down slots.
8. **Optional roles are deferred**: Shadow Lead, Photographer, and Metal Gate are only filled after all mandatory roles reach their MinCount. The draft report notes when optional roles are skipped. (Event Close Down is optional too, but is filled exclusively via second-duty redistribution rather than this pass.)
9. **Second-duty redistribution** assigns every Course Setup/OTD/NC volunteer a second duty at Water Table, Finish Line Funnel, Finish Line Results, or (overflow) Event Close Down; the draft shows these with the "Second duty (also Course Setup/OTD/NC)" reason and a distinct highlight. Course Setup, On The Day Registration and Number Collection themselves carry **zero** run-after capacity.
10. The **"Marshal (any point)"** role appears in the preference drop-down but never as a physical assignment in the draft; volunteers who select it are placed at a real Marshal Point.

## Notes

- **Depends on [[US28-volunteer-roster]]** for the volunteer register, role complement, run-after capacity, eligibility constraints, and the editable roster the draft is handed to.
- Season history that drives rotation/mix-up is the same data [[US29-volunteer-stats]] reports on.
- Bluebell 5 allocation is a separate story.
- **Revision (2026):** Course Setup, On The Day Registration and Number Collection used to let a subset of their volunteers run the race (Course Setup finished before the start; OTD/NC had run-after capacity). None of them do any more — every volunteer in those three roles instead gets a second duty via rule 8's redistribution. The "Run after" preference checkbox is hidden from the C2C allocate grid since it no longer does anything there. Copying an older roster or importing an older sheet drops "(to run)" / run-after on roles that no longer allow it (the import preview lists each one), and the roster add/edit forms hide "Will run after" for roles with zero run-after capacity. A role marked as a second-duty Source can't be given run-after capacity.
