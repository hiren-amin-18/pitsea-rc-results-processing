using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using RaceResults.Web.Models;
using RaceResults.Web.Services;

namespace RaceResults.Web.Controllers;

[Route("Events/{eventId:int}/Roster")]
public class VolunteerRosterController : Controller
{
    private readonly IVolunteerRosterService _roster;
    private readonly IVolunteerRosterExportService _export;
    private readonly IVolunteerRegistryService _volunteers;
    private readonly IVolunteerRoleService _roles;
    private readonly IRosterAllocator _allocator;
    private readonly IRosterDraftApplier _applier;
    private readonly IVolunteerRosterImportService _import;
    private readonly IAllocationGridService _grid;

    public VolunteerRosterController(
        IVolunteerRosterService roster,
        IVolunteerRosterExportService export,
        IVolunteerRegistryService volunteers,
        IVolunteerRoleService roles,
        IRosterAllocator allocator,
        IRosterDraftApplier applier,
        IVolunteerRosterImportService import,
        IAllocationGridService grid)
    {
        _roster = roster;
        _export = export;
        _volunteers = volunteers;
        _roles = roles;
        _allocator = allocator;
        _applier = applier;
        _import = import;
        _grid = grid;
    }

    [HttpGet("")]
    public IActionResult Index(int eventId)
    {
        var roster = _roster.GetRoster(eventId);
        ViewBag.Volunteers = _volunteers.GetVolunteers();
        ViewBag.Roles = _roles.GetRoles(roster.Event.EventType);
        return View(roster);
    }

    [HttpPost("Add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(VolunteerAssignmentInput input)
    {
        var result = await _roster.AddAssignmentAsync(input);
        StoreFeedback(result);
        return RedirectToAction(nameof(Index), new { eventId = input.EventId });
    }

    [HttpGet("Edit/{assignmentId:int}")]
    public IActionResult Edit(int eventId, int assignmentId)
    {
        if (!_roster.TryGetAssignmentForEdit(assignmentId, out var input, out var volunteerName)
            || input.EventId != eventId)
        {
            TempData["FeedbackType"] = "danger";
            TempData["FeedbackText"] = "Assignment not found.";
            return RedirectToAction(nameof(Index), new { eventId });
        }
        var roster = _roster.GetRoster(eventId);
        ViewBag.Roles = _roles.GetRoles(roster.Event.EventType);
        ViewBag.Event = roster.Event;
        ViewBag.VolunteerName = volunteerName;
        return View(input);
    }

    [HttpPost("Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(VolunteerAssignmentInput input)
    {
        var result = await _roster.UpdateAssignmentAsync(input);
        StoreFeedback(result);
        if (!result.Success)
        {
            return RedirectToAction(nameof(Edit), new { eventId = input.EventId, assignmentId = input.Id });
        }
        return RedirectToAction(nameof(Index), new { eventId = input.EventId });
    }

    [HttpPost("Remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int eventId, int assignmentId)
    {
        var result = await _roster.RemoveAssignmentAsync(assignmentId);
        StoreFeedback(result);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpPost("SetNoShow")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetNoShow(int eventId, int assignmentId, bool isNoShow)
    {
        var result = await _roster.SetNoShowAsync(assignmentId, isNoShow);
        StoreFeedback(result);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpPost("CopyPrevious")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyPrevious(int eventId)
    {
        var result = await _roster.CopyFromPreviousEventAsync(eventId);
        var feedbackLines = new List<string>();
        if (result.Success)
        {
            feedbackLines.Add($"Copied {result.CopiedCount} assignment(s) from the previous event.");
            foreach (var skipped in result.SkippedItems) feedbackLines.Add($"Warning: skipped {skipped}");
            TempData["FeedbackType"] = result.SkippedItems.Count > 0 ? "warning" : "success";
        }
        else
        {
            feedbackLines.Add($"Error: {result.ErrorMessage}");
            TempData["FeedbackType"] = "danger";
        }
        TempData["FeedbackText"] = string.Join("<br/>", feedbackLines);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpGet("QuickAssign/{roleId:int}")]
    public IActionResult QuickAssign(int eventId, int roleId)
    {
        var roster = _roster.GetRoster(eventId);
        var row = roster.ByCategory.Values.SelectMany(r => r).FirstOrDefault(r => r.Role.Id == roleId);
        if (row is null || row.Role.IsGenericPreference)
        {
            TempData["FeedbackType"] = "danger";
            TempData["FeedbackText"] = "Role not found on this roster.";
            return RedirectToAction(nameof(Index), new { eventId });
        }

        // Eligible = active, not yet assigned at this event, first-aid if required, on the allow-list if restricted.
        var assignedIds = roster.ByCategory.Values.SelectMany(r => r)
            .SelectMany(r => r.Assignments).Select(a => a.Volunteer.Id).ToHashSet();
        var allowList = row.Role.HasEligibilityRestriction
            ? _roles.GetEligibleVolunteerIds(roleId).ToHashSet()
            : null;
        var candidates = _volunteers.GetVolunteers()
            .Where(v => !assignedIds.Contains(v.Volunteer.Id))
            .Where(v => !row.Role.RequiresFirstAid || v.Volunteer.IsFirstAidTrained)
            .Where(v => allowList is null || allowList.Contains(v.Volunteer.Id))
            .ToList();

        ViewBag.Event = roster.Event;
        ViewBag.RoleRow = row;
        ViewBag.Candidates = candidates;
        return View();
    }

    [HttpPost("QuickAssign/{roleId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAssign(int eventId, int roleId, int[]? volunteerIds)
    {
        if (volunteerIds is null || volunteerIds.Length == 0)
        {
            TempData["FeedbackType"] = "warning";
            TempData["FeedbackText"] = "No volunteers were ticked.";
            return RedirectToAction(nameof(QuickAssign), new { eventId, roleId });
        }

        var combined = new OperationResult { Success = true };
        var added = 0;
        foreach (var volunteerId in volunteerIds.Distinct())
        {
            var result = await _roster.AddAssignmentAsync(new VolunteerAssignmentInput
            {
                EventId = eventId,
                VolunteerId = volunteerId,
                VolunteerRoleId = roleId
            });
            if (result.Success) added++;
            foreach (var w in result.Warnings) combined.Warnings.Add(w);
            foreach (var e in result.Errors) combined.Errors.Add(e);
        }
        combined.Messages.Add($"Added {added} of {volunteerIds.Distinct().Count()} volunteer(s) to the role.");
        combined.Success = added > 0;
        StoreFeedback(combined);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpGet("Allocate")]
    public IActionResult Allocate(int eventId)
    {
        var roster = _roster.GetRoster(eventId);
        ViewBag.Grid = _grid.GetGrid(eventId);
        ViewBag.Roles = _roles.GetRoles(roster.Event.EventType);
        ViewBag.Event = roster.Event;
        return View(new AllocationFormInput { EventId = eventId });
    }

    [HttpPost("Allocate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Allocate(AllocationFormInput input)
    {
        var candidates = (input.Candidates ?? new List<AllocationCandidate>())
            .Where(c => c.VolunteerId > 0)
            .ToList();
        // US40: remember the grid so Back from the draft (or a later revisit) restores it.
        await _grid.SaveGridAsync(input.EventId, candidates);
        var draft = _allocator.Propose(input.EventId, candidates);
        return View("Draft", draft);
    }

    [HttpPost("Apply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(int eventId, [FromForm] string draftJson, [FromForm] int[]? includeIndexes)
    {
        AllocationDraft? draft;
        try { draft = System.Text.Json.JsonSerializer.Deserialize<AllocationDraft>(draftJson); }
        catch { draft = null; }
        if (draft is null)
        {
            TempData["FeedbackType"] = "danger";
            TempData["FeedbackText"] = "Could not read the draft to apply.";
            return RedirectToAction(nameof(Index), new { eventId });
        }

        // US38: apply only the proposals ticked on the draft page.
        if (includeIndexes is not null)
        {
            var keep = includeIndexes.Where(i => i >= 0 && i < draft.Proposals.Count).ToHashSet();
            draft.Proposals = draft.Proposals.Where((_, i) => keep.Contains(i)).ToList();
        }
        if (draft.Proposals.Count == 0)
        {
            TempData["FeedbackType"] = "warning";
            TempData["FeedbackText"] = "No proposals were selected to apply.";
            return RedirectToAction(nameof(Index), new { eventId });
        }

        var result = await _applier.ApplyAsync(draft);
        StoreFeedback(result);
        return RedirectToAction(nameof(Index), new { eventId });
    }

    [HttpGet("Import")]
    public IActionResult Import(int eventId)
    {
        var roster = _roster.GetRoster(eventId);
        ViewBag.Event = roster.Event;
        ViewBag.HasExistingAssignments = roster.TotalAssigned > 0;
        return View();
    }

    [HttpPost("Import")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(8 * 1024 * 1024)]
    public IActionResult Import(int eventId, IFormFile file)
    {
        if (file is null || file.Length == 0)
        {
            TempData["FeedbackType"] = "danger";
            TempData["FeedbackText"] = "Pick a spreadsheet to upload.";
            return RedirectToAction(nameof(Import), new { eventId });
        }
        using var stream = file.OpenReadStream();
        var preview = _import.BuildPreview(eventId, stream);
        return View("ImportPreview", preview);
    }

    [HttpPost("ImportCommit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportCommit(RosterImportCommitInput input)
    {
        var result = await _import.CommitAsync(input);
        StoreFeedback(result);
        return RedirectToAction(nameof(Index), new { eventId = input.EventId });
    }

    [HttpGet("Pdf")]
    public IActionResult Pdf(int eventId)
    {
        var pdf = _export.ExportPdf(eventId);
        return File(pdf, "application/pdf", $"volunteer-roster-event-{eventId}.pdf");
    }

    [HttpGet("Excel")]
    public IActionResult Excel(int eventId)
    {
        var xlsx = _export.ExportExcel(eventId);
        return File(xlsx, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"volunteer-roster-event-{eventId}.xlsx");
    }

    private void StoreFeedback(OperationResult result)
    {
        var lines = new List<string>();
        lines.AddRange(result.Messages);
        lines.AddRange(result.Warnings.Select(w => $"Warning: {w}"));
        lines.AddRange(result.Errors.Select(e => $"Error: {e}"));
        TempData["FeedbackType"] = result.Success ? (result.Warnings.Count > 0 ? "warning" : "success") : "danger";
        TempData["FeedbackText"] = string.Join("<br/>", lines);
    }
}
