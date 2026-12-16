# Screenshots

A visual tour of the Pitsea RC Race Result Processor. See [Features](features.md) for the full capability list.

> **Note:** All names shown are anonymised demo data — every runner and volunteer name is a randomly generated pseudonym, and contact details (email, phone, external references) have been removed. Club names, dates, times, and statistics come from a representative Crown to Crown season. Long registry and roster lists are shown truncated to their top rows.

## Results & statistics

### Dashboard
The landing page shows the current event and live counts for entrants, finish rows, timing rows, and collated results, with quick links into the main workflows.

![Dashboard](../screenshots/01-home.png)

### Uploads
Upload entrant, finish-bib, and timing files for the current event in sequence, each with its expected columns, example files, and per-file validation.

![Uploads](../screenshots/02-uploads.png)

### Collated results
All finishers in order with name, club, gender, age, time, and gap to the winner — plus a banner when a timing beats a standing course record. Edit any row, disqualify, or export to PDF/CSV.

![Collated results](../screenshots/03-collated-results.png)

### Race statistics
Completion rate, gender split, finish-time percentiles, and chart breakdowns for gender, category, club, affiliation, and finishers-per-minute. Each chart carries value/percentage labels and an Expand button that opens it in a large modal.

![Race statistics](../screenshots/04-race-stats.png)

### Top 10 by category
Top ten finishers for Male, Female, Male U18, and Female U18 (Vet Male / Vet Female on Bluebell events).

![Top 10 by category](../screenshots/05-top10.png)

## Champions of Champions

### Leaderboard
Cumulative season scoring across the Crown to Crown series — top 10 per category earn points (10→1), with tie-break indicators (†) and multi-year navigation. Export to PDF or CSV.

![Champions leaderboard](../screenshots/06-champions.png)

### Per-event breakdown
Toggle **Show details** to expand each runner's points into a per-round breakdown across the season's scoring events (US44).

![Champions per-event breakdown](../screenshots/07-champions-detail.png)

### Course records
Records held per event type and category, with retained history and organiser-confirmed new-record detection.

![Course records](../screenshots/08-course-records.png)

## Runners & volunteers

### Runner registry
Persistent runners that per-event entrants link to, with race counts, editing, merging, and a possible-duplicates filter.

![Runner registry](../screenshots/09-runners.png)

### Volunteer register
Persistent volunteers with gender, first-aid and club-member flags, an optional runner link, last-volunteered tracking, and merge.

![Volunteer register](../screenshots/10-volunteers.png)

### Volunteer roles
The per-event-type role catalogue — default and min/max counts, run-after capacity, the second-duty setting (source / target / overflow), and flags for optional, restricted, first-aid, and generic-preference roles.

![Volunteer roles](../screenshots/11-volunteer-roles.png)

### Volunteer roster
Per-event roster grouped by Leadership / Finish Area / Course, with the Crown to Crown roles seeded by default, restricted-role allow-lists, fill counts, double-booking warnings, auto-allocation, import, and PDF/Excel export.

![Volunteer roster](../screenshots/12-volunteer-roster.png)

### Roster auto-allocation
Draft a roster automatically from each volunteer's usual preferences and the role rules — the allocator honours the priority rules, and you review and apply the result.

![Roster auto-allocation](../screenshots/13-roster-allocation.png)

### Volunteer statistics
Season recognition — total instances, unique volunteers, London Marathon ballot entries, a most-active leaderboard, and each volunteer's combined "ran X, volunteered Y" record.

![Volunteer statistics](../screenshots/14-volunteer-stats.png)

## Season & administration

### Season statistics
A per-year dashboard covering most-attended and ever-present runners, top clubs, fastest per category, most improved, and participation trends.

![Season statistics](../screenshots/15-season-dashboard.png)

### C2C season stats
Season-to-date across the Crown to Crown series — participation trend, new vs returning runners, cumulative unique runners, gender split, winner/median times, attendance distribution, top clubs, and the Champions points race.

![C2C season stats](../screenshots/16-c2c-season-stats.png)

### End-of-season review
The full racing year at a glance — Champions medals per category, runner and volunteer recognition, new course records, and the season awards. Exportable to PDF.

![End-of-season review](../screenshots/17-season-review.png)

### Event management
Create, edit, select current, archive, delete, and publish events, with a one-click season calendar generator. The per-row **Registration** button (Crown to Crown rows only) opens the Online Registration spreadsheet generator (US45); it's hidden on Bluebell 5 events.

![Event management](../screenshots/21-events-registration-button.png)

### Online Registration spreadsheet — upload
Per-C2C-event action: upload the two registration-platform CSVs (adults 18+ and U18, U18 identified by the `U18IsDependantOfUser` column) and preview before the spreadsheet is written.

![Online Registration upload](../screenshots/22-online-registration-upload.png)

### Online Registration spreadsheet — preview
Row counts, an inline row per raw *Club* value that didn't fuzzy-match a canonical name (pick a club, add it as new, or leave the text as typed), a collapsible list of clubs that matched confidently, and a **Generate spreadsheet** button that is only enabled once every unresolved club is answered.

![Online Registration preview](../screenshots/23-online-registration-preview.png)

### Clubs registry
Canonical clubs list under People → Clubs. Seeded with the club's agreed list, powers the fuzzy matcher on the Online Registration generator, and supports rename + deactivate (never hard-delete, so historic entrants keep matching). Adding a new club from the preview page persists into this list.

![Clubs registry](../screenshots/24-clubs-admin.png)

### Settings
Theme toggle, plus database backup and restore.

![Settings](../screenshots/19-settings.png)

### Dark mode
The whole app is theme-aware; the logo and charts adapt to the selected theme.

![Dark mode](../screenshots/20-dark-mode.png)
